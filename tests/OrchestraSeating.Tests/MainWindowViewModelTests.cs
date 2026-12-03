using System.Text;
using OrchestraSeating.Desktop.Localization;
using OrchestraSeating.Desktop.ViewModels;
using OrchestraSeating.Shared.Models;

namespace OrchestraSeating.Tests;

/// <summary>What the main window does with musicians and chairs, without the window itself.</summary>
[Collection(LanguageCollection.Name)]
public class MainWindowViewModelTests
{
    private readonly MemoryStore _store = new();
    private readonly MainWindowViewModel _viewModel;

    public MainWindowViewModelTests()
    {
        Localizer.Instance.SetLanguage("en");
        _viewModel = new MainWindowViewModel(_store);
    }

    private MusicianViewModel AddMusician(string name, string instrument)
    {
        _viewModel.NewMusicianName = name;
        _viewModel.NewMusicianInstrument = _viewModel.Catalog.Find(instrument);
        _viewModel.AddMusicianCommand.Execute(null);
        return _viewModel.Musicians.Single(m => m.Name == name.Trim());
    }

    private ChairViewModel FirstChair(string instrument) => _viewModel.Chairs.First(c => c.Instrument.Id == instrument);

    [Fact]
    public void Editing_a_musician_keeps_the_chair_and_can_be_undone()
    {
        var jan = AddMusician("Jan Jansen", StandardInstruments.Trumpet);
        var chair = FirstChair(StandardInstruments.Trumpet);
        _viewModel.Seat(jan, chair);

        _viewModel.EditMusician(jan, "  Jan de Vries ", jan.Instrument);

        var edited = _viewModel.FindMusician(jan.Id)!;
        Assert.Equal("Jan de Vries", edited.Name);
        Assert.Same(edited, _viewModel.Chairs.Single(c => c.Id == chair.Id).Musician);
        Assert.Equal("“Jan Jansen” is now called “Jan de Vries”.", _viewModel.StatusMessage);

        _viewModel.EditMusician(edited, "Jan de Vries", _viewModel.Catalog.Find(StandardInstruments.Trombone));
        Assert.StartsWith("Note: Jan de Vries (Trombone) is on a chair for Trumpet", _viewModel.StatusMessage);

        _viewModel.UndoCommand.Execute(null);
        Assert.Equal(StandardInstruments.Trumpet, _viewModel.FindMusician(jan.Id)!.Instrument.Id);
        _viewModel.UndoCommand.Execute(null);
        Assert.Equal("Jan Jansen", _viewModel.FindMusician(jan.Id)!.Name);
    }

    [Fact]
    public void Editing_without_a_change_or_with_an_empty_name_does_nothing()
    {
        var anna = AddMusician("Anna", StandardInstruments.Flute);
        var undoBefore = _viewModel.UndoToolTip;

        _viewModel.EditMusician(anna, "Anna", anna.Instrument);
        _viewModel.EditMusician(anna, "   ", anna.Instrument);

        Assert.Equal("Anna", _viewModel.FindMusician(anna.Id)!.Name);
        Assert.Equal(undoBefore, _viewModel.UndoToolTip);
    }

    [Fact]
    public void New_chair_joins_its_section_and_undo_puts_everything_back()
    {
        _viewModel.SelectedOrchestraType = OrchestraType.BigBand;
        _viewModel.StandardArrangementCommand.Execute(null);
        var trumpeter = AddMusician("Rosa", StandardInstruments.Trumpet);
        var trumpetChair = FirstChair(StandardInstruments.Trumpet);
        _viewModel.Seat(trumpeter, trumpetChair);
        var saxophoneRow = FirstChair(StandardInstruments.AltoSaxophone).Y;
        var before = _viewModel.Chairs.ToDictionary(c => c.Id, c => (c.X, c.Y));

        _viewModel.NewChairInstrument = _viewModel.Catalog.Find(StandardInstruments.AltoSaxophone);
        _viewModel.NewChairPart = "";
        _viewModel.AddChairCommand.Execute(null);

        var added = _viewModel.Chairs[^1];
        Assert.Equal(before.Count + 1, _viewModel.Chairs.Count);
        Assert.Equal(saxophoneRow, added.Y);
        var moved = _viewModel.Chairs.Where(c => before.TryGetValue(c.Id, out var p) && p != (c.X, c.Y)).ToList();
        Assert.All(moved, c => Assert.Equal(saxophoneRow, c.Y));
        Assert.Equal(trumpeter.Id, _viewModel.Chairs.Single(c => c.Id == trumpetChair.Id).Musician?.Id);
        Assert.StartsWith("Chair for Alto saxophone added next to the other chairs for Alto saxophone", _viewModel.StatusMessage);

        _viewModel.UndoCommand.Execute(null);
        Assert.Equal(before.Count, _viewModel.Chairs.Count);
        Assert.All(_viewModel.Chairs, c => Assert.Equal(before[c.Id], (c.X, c.Y)));
    }

    [Fact]
    public void Seat_automatically_uses_a_free_chair_of_the_own_instrument()
    {
        _viewModel.SelectedOrchestraType = OrchestraType.BigBand;
        _viewModel.StandardArrangementCommand.Execute(null);
        var trumpets = _viewModel.Chairs.Count(c => c.Instrument.Id == StandardInstruments.Trumpet);
        for (var i = 1; i <= trumpets; i++)
        {
            AddMusician($"Trumpeter {i}", StandardInstruments.Trumpet);
        }
        AddMusician("Extra trumpeter", StandardInstruments.Trumpet);
        AddMusician("Harpist", StandardInstruments.Harp);

        _viewModel.AutoSeatCommand.Execute(null);

        var seated = _viewModel.Chairs.Where(c => c.Musician is not null).ToList();
        Assert.Equal(trumpets, seated.Count);
        Assert.All(seated, c => Assert.Equal(c.Instrument, c.Musician!.Instrument));
        // One trumpeter too many (which one depends on the order) and the harpist have no chair.
        var withoutChair = _viewModel.Musicians.Where(m => !m.IsSeated).Select(m => m.Name).ToList();
        Assert.Equal(2, withoutChair.Count);
        Assert.Contains("Harpist", withoutChair);
        Assert.All(withoutChair, name => Assert.Contains(name, _viewModel.StatusMessage));
    }

    [Fact]
    public async Task Saved_arrangement_opens_again()
    {
        _viewModel.ArrangementName = "Spring concert";
        var anna = AddMusician("Anna", StandardInstruments.Cello);
        _viewModel.Seat(anna, FirstChair(StandardInstruments.Cello));
        await _viewModel.SaveCommand.ExecuteAsync(null);

        var other = new MainWindowViewModel(_store);
        await other.InitializeAsync();
        other.SelectedArrangement = "Spring concert";
        await other.OpenCommand.ExecuteAsync(null);

        Assert.Equal("Spring concert", other.ArrangementName);
        Assert.Equal(_viewModel.Chairs.Count, other.Chairs.Count);
        Assert.Equal("Anna", other.Chairs.Single(c => c.Musician is not null).Musician!.Name);
        Assert.Equal("Arrangement “Spring concert” opened.", other.StatusMessage);
    }

    [Fact]
    public async Task Exported_file_has_no_translated_names_and_imports_in_another_language()
    {
        Localizer.Instance.SetLanguage("de");
        _viewModel.ArrangementName = "Herbstkonzert";
        var custom = new Instrument { Id = StandardInstruments.CustomIdPrefix + "bagpipe", Name = "Dudelsack", Abbreviation = "Dds" };
        _viewModel.Catalog.Add(custom);
        AddMusician("Lena", StandardInstruments.Violin);
        AddMusician("Ewan", custom.Id);

        using var file = new MemoryStream();
        await _viewModel.ExportAsync(file, "Herbstkonzert.json");
        var json = Encoding.UTF8.GetString(file.ToArray());

        // Standard instruments by id only, in no language; custom instruments travel along.
        Assert.Contains("\"violin\"", json);
        Assert.DoesNotContain("Violine", json);
        Assert.Contains("Dudelsack", json);

        Localizer.Instance.SetLanguage("nl");
        var other = new MainWindowViewModel(new MemoryStore());
        var arrangement = await other.ReadImportAsync(new MemoryStream(file.ToArray()), "Herbstkonzert.json");
        Assert.NotNull(arrangement);
        await other.ImportAsync(arrangement);

        Assert.Equal("Viool", other.Musicians.Single(m => m.Name == "Lena").InstrumentName);
        Assert.Equal("Dudelsack", other.Musicians.Single(m => m.Name == "Ewan").InstrumentName);
        Assert.True(other.Catalog.Exists(custom.Id));
    }

    [Fact]
    public async Task Importing_something_else_than_an_arrangement_says_so()
    {
        var arrangement = await _viewModel.ReadImportAsync(new MemoryStream("{\"hello\": 1}"u8.ToArray()), "notes.json");

        Assert.Null(arrangement);
        Assert.Contains("notes.json", _viewModel.StatusMessage);
    }

    [Fact]
    public void Member_list_is_sorted_by_instrument_part_and_name()
    {
        AddMusician("Zoë", StandardInstruments.Violin);
        AddMusician("Bram", StandardInstruments.Cello);
        AddMusician("Anna", StandardInstruments.Violin);

        var list = _viewModel.MemberList();

        Assert.Equal(["Anna", "Zoë", "Bram"], list.Select(e => e.Name));
    }
}
