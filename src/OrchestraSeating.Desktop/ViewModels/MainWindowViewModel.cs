using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OrchestraSeating.Desktop.Localization;
using OrchestraSeating.Desktop.Services;
using OrchestraSeating.Shared.Models;
using OrchestraSeating.Shared.Storage;

namespace OrchestraSeating.Desktop.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    /// <summary>Names in the alphabetical order of the chosen language.</summary>
    private static StringComparer NameComparer => StringComparer.Create(Localizer.Instance.Culture, ignoreCase: true);

    /// <summary>Parts with numbers in numeric order ("2" before "10"), no part first.</summary>
    private static StringComparer PartComparer =>
        StringComparer.Create(Localizer.Instance.Culture, CompareOptions.IgnoreCase | CompareOptions.NumericOrdering);

    /// <summary>How many actions "Undo" can take back.</summary>
    private const int MaxUndo = 10;

    private readonly IArrangementStore _store;

    private readonly Action<string>? _languageChosen;

    /// <summary>
    /// The state from before each action, the latest action last. The description is a
    /// function, so the Undo tooltip follows a language switch.
    /// </summary>
    private readonly LinkedList<(Func<string> Action, Arrangement State)> _history = new();

    /// <summary>The name a new arrangement gets, in the language it was made in.</summary>
    private string _defaultName = L.Get("Main_DefaultName");

    /// <param name="languageChosen">Called with the language code when the user picks a language, to remember it.</param>
    public MainWindowViewModel(IArrangementStore store, Action<string>? languageChosen = null)
    {
        _store = store;
        _languageChosen = languageChosen;
        OrchestraTypes = Enum.GetValues<OrchestraType>().Select(t => new OrchestraTypeChoice(t)).ToList();
        _selectedOrchestraTypeChoice = OrchestraTypes[0];
        _arrangementName = _defaultName;
        _statusMessage = L.Get("Main_Welcome");
        _newMusicianInstrument = Catalog.All[0];
        _newChairInstrument = Catalog.All[0];
        SetChairs(StandardArrangements.Create(SelectedOrchestraType));
        Localizer.Instance.LanguageChanged += (_, _) => OnLanguageChanged();
    }

    public InstrumentCatalog Catalog { get; } = new();
    public ObservableCollection<Instrument> Instruments => Catalog.All;
    public ObservableCollection<ChairViewModel> Chairs { get; } = [];
    public ObservableCollection<MusicianViewModel> Musicians { get; } = [];
    public ObservableCollection<string> SavedArrangements { get; } = [];
    public IReadOnlyList<OrchestraTypeChoice> OrchestraTypes { get; }

    [ObservableProperty]
    private OrchestraTypeChoice _selectedOrchestraTypeChoice;

    public OrchestraType SelectedOrchestraType
    {
        get => SelectedOrchestraTypeChoice.Value;
        set => SelectedOrchestraTypeChoice = OrchestraTypes.First(c => c.Value == value);
    }

    public IReadOnlyList<LanguageOption> Languages => Localizer.Languages;

    /// <summary>The language of the app; choosing one switches at once and is remembered.</summary>
    public LanguageOption? SelectedLanguage
    {
        get => Localizer.Find(Localizer.Instance.Language);
        set
        {
            if (value is null || value.Code == Localizer.Instance.Language)
            {
                return;
            }
            Localizer.Instance.SetLanguage(value.Code);
            _languageChosen?.Invoke(value.Code);
        }
    }

    [ObservableProperty]
    private string _arrangementName;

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
    private string _statusMessage;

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
            StatusMessage = L.Format("Main_LoadFailed", Describe(ex));
        }
        UpdateSeating();

        if (migration is { Migrated: true })
        {
            StatusMessage = migration.Failed.Count == 0
                ? L.Format("Migration_Done", migration.BackupFolder)
                : L.Format("Migration_Partly", string.Join(", ", migration.Failed), migration.BackupFolder);
        }
    }

    /// <summary>A readable explanation of an error for the status bar.</summary>
    private static string Describe(Exception ex) => ex switch
    {
        InvalidArrangementNameException name => L.Format("Error_InvalidName", name.Name),
        SeatingFileException { Error: SeatingFileError.TooNew } => L.Get("Error_FileTooNew"),
        SeatingFileException => L.Get("Error_FileInvalid"),
        _ => ex.Message,
    };

    /// <summary>Puts every text that code has put together into the new language.</summary>
    private void OnLanguageChanged()
    {
        foreach (var choice in OrchestraTypes)
        {
            choice.Refresh();
        }
        // The catalog first: chairs put their texts together from the instrument names.
        Catalog.RefreshTexts();
        foreach (var chair in Chairs)
        {
            chair.RefreshTexts();
        }

        // An arrangement that still has the default name gets the default name of the new language.
        var newDefault = L.Get("Main_DefaultName");
        if (ArrangementName == _defaultName)
        {
            ArrangementName = newDefault;
        }
        _defaultName = newDefault;

        OnPropertyChanged(nameof(UndoToolTip));
        OnPropertyChanged(nameof(SelectedLanguage));
        UpdateSeating();
        StatusMessage = L.Get("Language_Changed");
    }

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

        var name = musician.Name;
        Remember(() => L.Format("Action_Seat", name));
        foreach (var other in Chairs.Where(c => c.Musician == musician && c != chair))
        {
            other.Musician = null;
        }
        chair.Musician = musician;

        if (musician.Instrument != chair.Instrument)
        {
            StatusMessage = L.Format("Seat_WrongInstrument", musician.Name, musician.InstrumentName, chair.Instrument.Name);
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

        var oldName = musician.Name;
        Remember(() => L.Format("Action_EditMusician", oldName));
        var state = Snapshot();
        var model = state.Musicians.First(m => m.Id == musician.Id);
        (model.Name, model.InstrumentId) = (name, instrument.Id);
        Show(state);

        var chair = Chairs.FirstOrDefault(c => c.Musician?.Id == musician.Id);
        StatusMessage = chair is not null && chair.Instrument != instrument
            ? L.Format("EditMusician_WrongInstrument", name, instrument.Name, chair.Instrument.Name)
            : name != musician.Name
                ? L.Format("EditMusician_Renamed", musician.Name, name)
                : L.Format("EditMusician_NewInstrument", name, instrument.Name);
    }

    private bool CanAddMusician() => !string.IsNullOrWhiteSpace(NewMusicianName) && NewMusicianInstrument is not null;

    [RelayCommand(CanExecute = nameof(CanAddMusician))]
    private void AddMusician()
    {
        var name = NewMusicianName.Trim();
        Remember(() => L.Format("Action_AddMusician", name));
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

        Remember(() => L.Get("Action_AddChair"));
        for (var i = 0; i < Chairs.Count; i++)
        {
            (Chairs[i].X, Chairs[i].Y) = result.Chairs[i];
        }
        var (x, y) = result.NewChair;
        InsertChair(new Chair { InstrumentId = instrument.Id, Part = part, X = x, Y = y });
        UpdateSeating();

        var description = part.Length == 0 ? instrument.Name : $"{instrument.Name} ({part})";
        StatusMessage = neighbours.Count == 0
            ? L.Format("AddChair_Done", description)
            : result.ShiftedCount switch
            {
                0 => L.Format("AddChair_DoneNextTo", description, nextTo),
                1 => L.Format("AddChair_DoneNextToShiftedOne", description, nextTo),
                var n => L.Format("AddChair_DoneNextToShifted", description, nextTo, n),
            };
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
            return (samePart, L.Format("NextTo_SamePart", instrument.Name, part));
        }
        if (Find(c => c.Instrument == instrument) is { Count: > 0 } sameInstrument)
        {
            return (sameInstrument, L.Format("NextTo_SameInstrument", instrument.Name));
        }
        // "Other" is a collection of unrelated instruments, not a section to sit next to.
        var group = instrument.Group == InstrumentGroup.Other ? null : L.Get($"NextTo_{instrument.Group}");
        if (group is not null && Find(c => c.Instrument.Group == instrument.Group) is { Count: > 0 } sameGroup)
        {
            return (sameGroup, group);
        }
        return ([], "");
    }

    [RelayCommand]
    private void StandardArrangement()
    {
        Remember(() => L.Get("Action_StandardArrangement"));
        SetChairs(StandardArrangements.Create(SelectedOrchestraType));
        StatusMessage = L.Format("StandardArrangement_Done", DisplayNames.InSentence(SelectedOrchestraType));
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
            Remember(() => L.Get("Action_AutoSeat"), state);
        }

        StatusMessage = noChair.Count == 0
            ? L.Get("AutoSeat_Done")
            : L.Format("AutoSeat_NoChair", string.Join(", ", noChair));
    }

    /// <summary>
    /// Tidies up the spacing between the chairs: rows are put on one arc (or straight line)
    /// with equal spacing; the order and outer chairs of each row stay the same.
    /// </summary>
    [RelayCommand]
    private void AlignChairs()
    {
        Remember(() => L.Get("Action_AlignChairs"));
        var aligned = ChairAlignment.Align(Chairs.Select(c => (c.X, c.Y)).ToList());
        for (var i = 0; i < Chairs.Count; i++)
        {
            (Chairs[i].X, Chairs[i].Y) = aligned[i];
        }
        StatusMessage = L.Get("AlignChairs_Done");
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
            StatusMessage = L.Format("Save_Done", arrangement.Name);
        }
        catch (Exception ex)
        {
            StatusMessage = L.Format("Save_Failed", Describe(ex));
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
                StatusMessage = L.Format("Open_NotFound", name);
                return;
            }

            var openedName = arrangement.Name;
            Remember(() => L.Format("Action_Open", openedName));
            await ShowWithInstrumentsAsync(arrangement);
            StatusMessage = L.Format("Open_Done", arrangement.Name);
        }
        catch (Exception ex)
        {
            StatusMessage = L.Format("Open_Failed", Describe(ex));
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
            StatusMessage = L.Format("Export_Done", fileName);
        }
        catch (Exception ex)
        {
            StatusMessage = L.Format("Export_Failed", ex.Message);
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
                StatusMessage = L.Format("Import_NoArrangement", fileName);
                return null;
            }

            arrangement.Name = string.IsNullOrWhiteSpace(arrangement.Name)
                ? Path.GetFileNameWithoutExtension(fileName)
                : arrangement.Name.Trim();
            return arrangement;
        }
        catch (SeatingFileException ex) when (ex.Error == SeatingFileError.TooNew)
        {
            StatusMessage = L.Format("Import_TooNew", fileName);
            return null;
        }
        catch (SeatingFileException)
        {
            StatusMessage = L.Format("Import_Invalid", fileName);
            return null;
        }
        catch (Exception ex)
        {
            StatusMessage = L.Format("Import_Failed", Describe(ex));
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
            var importedName = arrangement.Name;
            Remember(() => L.Format("Action_Import", importedName));
            await ShowWithInstrumentsAsync(arrangement);
            await RefreshSavedAsync();
            SelectedArrangement = arrangement.Name;
            StatusMessage = L.Format("Import_Done", arrangement.Name);
        }
        catch (Exception ex)
        {
            StatusMessage = L.Format("Import_Failed", Describe(ex));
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
        var name = chair.Musician?.Name;
        Remember(() => L.Format("Action_ClearChair", name));
        chair.Musician = null;
    }

    private void RemoveChair(ChairViewModel chair)
    {
        Remember(() => L.Get("Action_RemoveChair"));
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
        var name = musician.Name;
        Remember(() => L.Format("Action_RemoveMusician", name));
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
    private void Remember(Func<string> action) => Remember(action, Snapshot());

    private void Remember(Func<string> action, Arrangement state)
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
        Remember(() => L.Get("Action_MoveChair"), state);
    }

    public bool CanUndo => _history.Count > 0;

    public string UndoToolTip => _history.Last is { } last
        ? L.Format("Undo_ToolTip", last.Value.Action())
        : L.Get("Undo_Nothing");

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
        StatusMessage = L.Format("Undo_Done", action());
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
        SeatingSummary = L.Format("Main_Summary", seated.Count, Musicians.Count, occupied, Chairs.Count);
    }
}
