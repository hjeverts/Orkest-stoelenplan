using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OrchestraSeating.Desktop.Services;
using OrchestraSeating.Shared.Models;
using OrchestraSeating.Shared.Storage;

namespace OrchestraSeating.Desktop.ViewModels;

// User-facing texts in this file are still Dutch; they move to the translation files when the
// app becomes multilingual.
public partial class MainWindowViewModel : ObservableObject
{
    private static readonly StringComparer NameComparer =
        StringComparer.Create(CultureInfo.GetCultureInfo("nl-NL"), ignoreCase: true);

    /// <summary>Parts with numbers in numeric order ("2" before "10"), no part first.</summary>
    private static readonly StringComparer PartComparer =
        StringComparer.Create(CultureInfo.GetCultureInfo("nl-NL"), CompareOptions.IgnoreCase | CompareOptions.NumericOrdering);

    /// <summary>How many actions "Undo" can take back.</summary>
    private const int MaxUndo = 10;

    private readonly IArrangementStore _store;

    /// <summary>The state from before each action, the latest action last.</summary>
    private readonly LinkedList<(string Action, Arrangement State)> _history = new();

    public MainWindowViewModel(IArrangementStore store)
    {
        _store = store;
        _newMusicianInstrument = Catalog.All[0];
        _newChairInstrument = Catalog.All[0];
        SetChairs(StandardArrangements.Create(SelectedOrchestraType));
    }

    public InstrumentCatalog Catalog { get; } = new();
    public ObservableCollection<Instrument> Instruments => Catalog.All;
    public ObservableCollection<ChairViewModel> Chairs { get; } = [];
    public ObservableCollection<MusicianViewModel> Musicians { get; } = [];
    public ObservableCollection<string> SavedArrangements { get; } = [];
    public IReadOnlyList<OrchestraType> OrchestraTypes { get; } = Enum.GetValues<OrchestraType>();

    [ObservableProperty]
    private OrchestraType _selectedOrchestraType = OrchestraType.SymphonyOrchestra;

    [ObservableProperty]
    private string _arrangementName = "Nieuwe opstelling";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenCommand))]
    private string? _selectedArrangement;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddMusicianCommand))]
    private string _newMusicianName = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddMusicianCommand))]
    private Instrument? _newMusicianInstrument;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddChairCommand))]
    private Instrument? _newChairInstrument;

    [ObservableProperty]
    private string _newChairPart = "";

    [ObservableProperty]
    private string _statusMessage = "Voeg musici toe en sleep ze naar een stoel. Stoelen zelf kun je ook verslepen.";

    [ObservableProperty]
    private string _seatingSummary = "";

    /// <summary>
    /// Loads the saved data. <paramref name="migrate"/> first converts data of an older
    /// version, if the store needs that.
    /// </summary>
    public async Task InitializeAsync(Func<Task<MigrationReport>>? migrate = null)
    {
        MigrationReport? migration = null;
        try
        {
            if (migrate is not null)
            {
                migration = await migrate();
            }
            foreach (var instrument in await _store.GetCustomInstrumentsAsync())
            {
                Catalog.Add(instrument);
            }
            await RefreshSavedAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Kon opgeslagen gegevens niet ophalen: {Describe(ex)}";
        }
        UpdateSeating();

        if (migration is { Migrated: true })
        {
            StatusMessage = migration.Failed.Count == 0
                ? $"Je opgeslagen gegevens zijn omgezet naar het nieuwe bestandsformaat. Een reservekopie staat in {migration.BackupFolder}."
                : $"Je opgeslagen gegevens zijn omgezet naar het nieuwe bestandsformaat, behalve {string.Join(", ", migration.Failed)}: "
                  + $"die konden niet gelezen worden en staan alleen in de reservekopie in {migration.BackupFolder}.";
        }
    }

    /// <summary>A readable explanation of an error for the status bar.</summary>
    private static string Describe(Exception ex) => ex switch
    {
        InvalidArrangementNameException name => $"\"{name.Name}\" kan niet als naam voor een opstelling gebruikt worden.",
        SeatingFileException { Error: SeatingFileError.TooNew } => "het bestand is gemaakt met een nieuwere versie van Orkest stoelenplan; werk de app bij.",
        SeatingFileException => "het bestand is geen geldig stoelenplan.",
        _ => ex.Message,
    };

    public ManageInstrumentsViewModel CreateManageInstruments()
        => new(Catalog, _store, IsInUse);

    private bool IsInUse(Instrument instrument)
        => Chairs.Any(c => c.Instrument == instrument) || Musicians.Any(m => m.Instrument == instrument);

    /// <summary>
    /// Puts a musician on a chair. If the musician was already seated somewhere, that chair
    /// becomes free; if someone was on the target chair, they become "not seated" again.
    /// </summary>
    public void Seat(MusicianViewModel musician, ChairViewModel chair)
    {
        if (chair.Musician == musician)
        {
            return;
        }

        Remember($"{musician.Name} plaatsen");
        foreach (var other in Chairs.Where(c => c.Musician == musician && c != chair))
        {
            other.Musician = null;
        }
        chair.Musician = musician;

        if (musician.Instrument != chair.Instrument)
        {
            StatusMessage = $"Let op: {musician.Name} ({musician.InstrumentName}) zit nu op een stoel voor {chair.Instrument.Name}.";
        }
    }

    public MusicianViewModel? FindMusician(Guid id) => Musicians.FirstOrDefault(m => m.Id == id);

    /// <summary>
    /// Changes the name and/or instrument of a musician. If they already have a chair, they
    /// stay there; if the new instrument does not match that chair, a warning follows.
    /// </summary>
    public void EditMusician(MusicianViewModel musician, string name, Instrument instrument)
    {
        name = name.Trim();
        if (name.Length == 0 || (name == musician.Name && instrument == musician.Instrument))
        {
            return;
        }

        Remember($"{musician.Name} wijzigen");
        var state = Snapshot();
        var model = state.Musicians.First(m => m.Id == musician.Id);
        (model.Name, model.InstrumentId) = (name, instrument.Id);
        Show(state);

        var chair = Chairs.FirstOrDefault(c => c.Musician?.Id == musician.Id);
        StatusMessage = chair is not null && chair.Instrument != instrument
            ? $"Let op: {name} ({instrument.Name}) zit op een stoel voor {chair.Instrument.Name}."
            : name != musician.Name
                ? $"\"{musician.Name}\" heet nu \"{name}\"."
                : $"{name} speelt nu {instrument.Name}.";
    }

    private bool CanAddMusician() => !string.IsNullOrWhiteSpace(NewMusicianName) && NewMusicianInstrument is not null;

    [RelayCommand(CanExecute = nameof(CanAddMusician))]
    private void AddMusician()
    {
        Remember($"{NewMusicianName.Trim()} toevoegen");
        InsertMusician(new Musician { Name = NewMusicianName.Trim(), InstrumentId = NewMusicianInstrument!.Id });
        NewMusicianName = "";
        UpdateSeating();
    }

    private bool CanAddChair() => NewChairInstrument is not null;

    /// <summary>
    /// Puts a new chair next to the chairs it belongs with, in the same row if possible; the
    /// chairs in that row shift a little to make room when needed.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanAddChair))]
    private void AddChair()
    {
        var instrument = NewChairInstrument!;
        var part = NewChairPart.Trim();
        var (neighbours, nextTo) = ChooseNeighbours(instrument, part);
        var result = ChairPlacement.Find(Chairs.Select(c => (c.X, c.Y)).ToList(), neighbours);

        Remember("stoel toevoegen");
        for (var i = 0; i < Chairs.Count; i++)
        {
            (Chairs[i].X, Chairs[i].Y) = result.Chairs[i];
        }
        var (x, y) = result.NewChair;
        InsertChair(new Chair { InstrumentId = instrument.Id, Part = part, X = x, Y = y });
        UpdateSeating();

        var description = part.Length == 0 ? instrument.Name : $"{instrument.Name} ({part})";
        StatusMessage = neighbours.Count == 0
            ? $"Stoel voor {description} toegevoegd; sleep hem naar de juiste plek."
            : $"Stoel voor {description} toegevoegd bij {nextTo}"
              + (result.ShiftedCount switch
              {
                  0 => ".",
                  1 => "; 1 stoel is een stukje opgeschoven.",
                  var n => $"; {n} stoelen zijn een stukje opgeschoven.",
              });
    }

    /// <summary>
    /// The chairs a new chair belongs with: the same part of the same instrument, otherwise the
    /// same instrument, otherwise the same instrument group. <c>NextTo</c> describes them for
    /// the status bar.
    /// </summary>
    private (List<int> Neighbours, string NextTo) ChooseNeighbours(Instrument instrument, string part)
    {
        List<int> Find(Func<ChairViewModel, bool> matches) => Enumerable.Range(0, Chairs.Count).Where(i => matches(Chairs[i])).ToList();

        if (part.Length > 0
            && Find(c => c.Instrument == instrument && c.Part.Equals(part, StringComparison.OrdinalIgnoreCase)) is { Count: > 0 } samePart)
        {
            return (samePart, $"de andere stoelen voor {instrument.Name} ({part})");
        }
        if (Find(c => c.Instrument == instrument) is { Count: > 0 } sameInstrument)
        {
            return (sameInstrument, $"de andere stoelen voor {instrument.Name}");
        }
        var group = instrument.Group switch
        {
            InstrumentGroup.Strings => "de strijkers",
            InstrumentGroup.Woodwinds => "de houtblazers",
            InstrumentGroup.Saxophones => "de saxofoons",
            InstrumentGroup.Brass => "het koper",
            InstrumentGroup.Percussion => "het slagwerk",
            InstrumentGroup.RhythmSection => "de ritmesectie",
            _ => null,
        };
        if (group is not null && Find(c => c.Instrument.Group == instrument.Group) is { Count: > 0 } sameGroup)
        {
            return (sameGroup, group);
        }
        return ([], "");
    }

    [RelayCommand]
    private void StandardArrangement()
    {
        Remember("standaardopstelling");
        SetChairs(StandardArrangements.Create(SelectedOrchestraType));
        StatusMessage = $"Standaardopstelling voor een {DisplayNames.Of(SelectedOrchestraType).ToLowerInvariant()} neergezet; alle stoelen zijn weer leeg.";
    }

    /// <summary>
    /// Seats everyone who has no chair yet on an empty chair for their own instrument, in the
    /// order of the musician list: highest part first (Solo, 1, Rep, 2, …) and within a part
    /// from the front (near the conductor) to the back.
    /// </summary>
    [RelayCommand]
    private void AutoSeat()
    {
        var state = Snapshot();
        var seated = 0;
        var freeChairs = Chairs
            .Where(c => c.Musician is null)
            .OrderBy(c => PartRank(c.Part))
            .ThenBy(c => Math.Pow(c.X - Arrangement.ConductorX, 2) + Math.Pow(c.Y - Arrangement.ConductorY, 2))
            .ToList();

        var noChair = new List<string>();
        foreach (var musician in Musicians.Where(m => !m.IsSeated).ToList())
        {
            var chair = freeChairs.FirstOrDefault(c => c.Instrument == musician.Instrument);
            if (chair is null)
            {
                noChair.Add(musician.Name);
                continue;
            }
            chair.Musician = musician;
            freeChairs.Remove(chair);
            seated++;
        }

        if (seated > 0)
        {
            Remember("automatisch indelen", state);
        }

        StatusMessage = noChair.Count == 0
            ? "Iedereen is ingedeeld."
            : $"Geen vrije stoel voor het eigen instrument van: {string.Join(", ", noChair)}.";
    }

    /// <summary>
    /// Tidies up the spacing between the chairs: rows are put on one arc (or straight line)
    /// with equal spacing; the order and outer chairs of each row stay the same.
    /// </summary>
    [RelayCommand]
    private void AlignChairs()
    {
        Remember("stoelen uitlijnen");
        var aligned = ChairAlignment.Align(Chairs.Select(c => (c.X, c.Y)).ToList());
        for (var i = 0; i < Chairs.Count; i++)
        {
            (Chairs[i].X, Chairs[i].Y) = aligned[i];
        }
        StatusMessage = "Stoelen uitgelijnd. Niet tevreden? Gebruik Ongedaan maken.";
    }

    /// <summary>
    /// Order in which parts are filled. "Rep" (repiano, brass band) falls between the 1st and
    /// 2nd cornets; unknown parts come last.
    /// </summary>
    private static double PartRank(string part) => part.ToLowerInvariant() switch
    {
        "" or "solo" => 0,
        "rep" or "repiano" => 1.5,
        _ when int.TryParse(part, out var number) => number,
        _ => 100,
    };

    /// <summary>The arrangement as shown on screen, including the custom instruments it uses.</summary>
    private Arrangement CurrentArrangement()
    {
        var used = Chairs.Select(c => c.Instrument).Concat(Musicians.Select(m => m.Instrument)).ToHashSet();
        return new Arrangement
        {
            Name = ArrangementName.Trim(),
            Musicians = Musicians.Select(m => m.Model).ToList(),
            Chairs = Chairs.Select(c => c.ToModel()).ToList(),
            CustomInstruments = Catalog.Custom.Where(used.Contains).ToList(),
        };
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        var arrangement = CurrentArrangement();

        try
        {
            await _store.SaveAsync(arrangement);
            await RefreshSavedAsync();
            SelectedArrangement = arrangement.Name;
            StatusMessage = $"Opstelling \"{arrangement.Name}\" opgeslagen.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Opslaan mislukt: {Describe(ex)}";
        }
    }

    private bool CanOpen() => SelectedArrangement is not null;

    [RelayCommand(CanExecute = nameof(CanOpen))]
    private async Task OpenAsync()
    {
        if (SelectedArrangement is not { } name)
        {
            return;
        }

        try
        {
            if (await _store.LoadAsync(name) is not { } arrangement)
            {
                StatusMessage = $"Opstelling \"{name}\" bestaat niet (meer).";
                return;
            }

            Remember($"\"{arrangement.Name}\" openen");
            await ShowWithInstrumentsAsync(arrangement);
            StatusMessage = $"Opstelling \"{arrangement.Name}\" geopend.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Openen mislukt: {Describe(ex)}";
        }
    }

    /// <summary>Shows an arrangement and adopts any custom instruments from it that are not known yet.</summary>
    private async Task ShowWithInstrumentsAsync(Arrangement arrangement)
    {
        var added = arrangement.CustomInstruments.Where(i => !Catalog.Exists(i.Id)).ToList();
        foreach (var instrument in added)
        {
            Catalog.Add(instrument);
        }
        if (added.Count > 0)
        {
            await _store.SaveCustomInstrumentsAsync(Catalog.Custom);
        }

        Show(arrangement);
    }

    /// <summary>Replaces everything on screen (name, musicians and chairs) with <paramref name="arrangement"/>.</summary>
    private void Show(Arrangement arrangement)
    {
        Musicians.Clear();
        foreach (var musician in arrangement.Musicians)
        {
            InsertMusician(musician);
        }
        SetChairs(arrangement.Chairs);
        ArrangementName = arrangement.Name;
    }

    /// <summary>Writes the arrangement on screen as JSON to <paramref name="target"/>, e.g. a chosen file.</summary>
    public async Task ExportAsync(Stream target, string fileName)
    {
        try
        {
            await using (var writer = new StreamWriter(target, leaveOpen: true))
            {
                await writer.WriteAsync(SeatingFile.Write(CurrentArrangement()));
            }
            StatusMessage = $"Opstelling geëxporteerd naar \"{fileName}\".";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Exporteren mislukt: {ex.Message}";
        }
    }

    /// <summary>
    /// Reads an exported arrangement, also one exported by an older version. Without a name in
    /// the file, the file name is used. Returns <c>null</c> (with a message in the status bar)
    /// if the file is unusable.
    /// </summary>
    public async Task<Arrangement?> ReadImportAsync(Stream source, string fileName)
    {
        try
        {
            var contents = await SeatingFile.ReadAsync(source);
            if (contents.Arrangement is not { } arrangement || (arrangement.Chairs.Count == 0 && arrangement.Musicians.Count == 0))
            {
                StatusMessage = $"\"{fileName}\" bevat geen opstelling.";
                return null;
            }

            arrangement.Name = string.IsNullOrWhiteSpace(arrangement.Name)
                ? Path.GetFileNameWithoutExtension(fileName)
                : arrangement.Name.Trim();
            return arrangement;
        }
        catch (SeatingFileException ex) when (ex.Error == SeatingFileError.TooNew)
        {
            StatusMessage = $"\"{fileName}\" is gemaakt met een nieuwere versie van Orkest stoelenplan; werk de app bij.";
            return null;
        }
        catch (SeatingFileException)
        {
            StatusMessage = $"\"{fileName}\" is geen geldig stoelenplan-bestand.";
            return null;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Importeren mislukt: {Describe(ex)}";
            return null;
        }
    }

    public bool NameExists(string name) => SavedArrangements.Contains(name.Trim(), StringComparer.OrdinalIgnoreCase);

    /// <summary>First free variant of <paramref name="name"/>: "Name (2)", "Name (3)", …</summary>
    public string FreeName(string name)
    {
        var number = 2;
        while (NameExists($"{name} ({number})"))
        {
            number++;
        }
        return $"{name} ({number})";
    }

    /// <summary>Saves an imported arrangement in the user's list and shows it.</summary>
    public async Task ImportAsync(Arrangement arrangement)
    {
        try
        {
            await _store.SaveAsync(arrangement);
            Remember($"\"{arrangement.Name}\" importeren");
            await ShowWithInstrumentsAsync(arrangement);
            await RefreshSavedAsync();
            SelectedArrangement = arrangement.Name;
            StatusMessage = $"Opstelling \"{arrangement.Name}\" geïmporteerd.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Importeren mislukt: {Describe(ex)}";
        }
    }

    private async Task RefreshSavedAsync()
    {
        var names = await _store.GetNamesAsync();
        SavedArrangements.Clear();
        foreach (var name in names)
        {
            SavedArrangements.Add(name);
        }
    }

    private void SetChairs(IEnumerable<Chair> chairs)
    {
        foreach (var chair in Chairs)
        {
            chair.PropertyChanged -= OnChairPropertyChanged;
        }
        Chairs.Clear();
        foreach (var chair in chairs)
        {
            InsertChair(chair);
        }
        UpdateSeating();
    }

    private void InsertChair(Chair model)
    {
        var musician = model.MusicianId is { } id ? FindMusician(id) : null;
        var chair = new ChairViewModel(model, Catalog.Find(model.InstrumentId), musician, ClearChair, RemoveChair);
        chair.PropertyChanged += OnChairPropertyChanged;
        Chairs.Add(chair);
    }

    private void ClearChair(ChairViewModel chair)
    {
        Remember($"stoel leegmaken ({chair.Musician?.Name})");
        chair.Musician = null;
    }

    private void RemoveChair(ChairViewModel chair)
    {
        Remember("stoel verwijderen");
        chair.PropertyChanged -= OnChairPropertyChanged;
        Chairs.Remove(chair);
        UpdateSeating();
    }

    /// <summary>Adds a musician in the right place: sorted by instrument and then name.</summary>
    private void InsertMusician(Musician model)
    {
        var musician = new MusicianViewModel(model, Catalog.Find(model.InstrumentId), RemoveMusician);
        var index = 0;
        while (index < Musicians.Count && Compare(Musicians[index], musician) <= 0)
        {
            index++;
        }
        Musicians.Insert(index, musician);
    }

    /// <summary>
    /// All musicians for the member list, sorted by instrument, part and name. The part is the
    /// part of the chair the musician sits on (empty if they are not seated yet).
    /// </summary>
    public IReadOnlyList<MemberListEntry> MemberList()
    {
        var partPerMusician = Chairs
            .Where(c => c.Musician is not null)
            .ToDictionary(c => c.Musician!, c => c.Part);

        return Musicians
            .Select(m => new MemberListEntry(m.Name, m.Instrument, partPerMusician.GetValueOrDefault(m, "")))
            .OrderBy(e => Catalog.SortOrder(e.Instrument))
            .ThenBy(e => e.Part, PartComparer)
            .ThenBy(e => e.Name, NameComparer)
            .ToList();
    }

    private int Compare(MusicianViewModel a, MusicianViewModel b)
    {
        var instrument = Catalog.SortOrder(a.Instrument).CompareTo(Catalog.SortOrder(b.Instrument));
        return instrument != 0 ? instrument : NameComparer.Compare(a.Name, b.Name);
    }

    private void RemoveMusician(MusicianViewModel musician)
    {
        Remember($"{musician.Name} verwijderen");
        foreach (var chair in Chairs.Where(c => c.Musician == musician))
        {
            chair.Musician = null;
        }
        Musicians.Remove(musician);
        UpdateSeating();
    }

    private void OnChairPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ChairViewModel.Musician))
        {
            UpdateSeating();
        }
    }

    // --- Undo -----------------------------------------------------------------

    /// <summary>
    /// Keeps the current state just before an action, so "Undo" can go back to it. Only the
    /// last <see cref="MaxUndo"/> actions are remembered.
    /// </summary>
    private void Remember(string action) => Remember(action, Snapshot());

    private void Remember(string action, Arrangement state)
    {
        _history.AddLast((action, state));
        if (_history.Count > MaxUndo)
        {
            _history.RemoveFirst();
        }
        HistoryChanged();
    }

    /// <summary>
    /// A chair was dragged with the mouse. The plan already shows the new position, so the
    /// remembered state gets the chair's old position.
    /// </summary>
    public void ChairMoved(ChairViewModel chair, double fromX, double fromY)
    {
        var state = Snapshot();
        var model = state.Chairs.First(c => c.Id == chair.Id);
        (model.X, model.Y) = (fromX, fromY);
        Remember("stoel verplaatsen", state);
    }

    public bool CanUndo => _history.Count > 0;

    public string UndoToolTip => _history.Last is { } last
        ? $"Maak ongedaan: {last.Value.Action} (Ctrl+Z)"
        : "Er is niets om ongedaan te maken";

    [RelayCommand(CanExecute = nameof(CanUndo))]
    private void Undo()
    {
        if (_history.Last is not { } last)
        {
            return;
        }

        _history.RemoveLast();
        var (action, state) = last.Value;
        Show(state);
        HistoryChanged();
        StatusMessage = $"Ongedaan gemaakt: {action}.";
    }

    private void HistoryChanged()
    {
        UndoCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(UndoToolTip));
    }

    /// <summary>A separate copy of what is on screen now (including the name, not trimmed).</summary>
    private Arrangement Snapshot() => new()
    {
        Name = ArrangementName,
        Musicians = Musicians.Select(m => new Musician { Id = m.Id, Name = m.Model.Name, InstrumentId = m.Model.InstrumentId }).ToList(),
        Chairs = Chairs.Select(c => c.ToModel()).ToList(),
    };

    private void UpdateSeating()
    {
        var seated = Chairs.Select(c => c.Musician).OfType<MusicianViewModel>().ToHashSet();
        foreach (var musician in Musicians)
        {
            musician.IsSeated = seated.Contains(musician);
        }

        var occupied = Chairs.Count(c => c.Musician is not null);
        SeatingSummary =
            $"{seated.Count} van {Musicians.Count} musici geplaatst · {occupied} van {Chairs.Count} stoelen bezet";
    }
}
