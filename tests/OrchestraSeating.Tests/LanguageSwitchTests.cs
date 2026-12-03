using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using OrchestraSeating.Desktop.Localization;
using OrchestraSeating.Desktop.ViewModels;
using OrchestraSeating.Desktop.Views;
using OrchestraSeating.Shared.Models;

namespace OrchestraSeating.Tests;

[Collection(LanguageCollection.Name)]
public class LanguageSwitchTests
{
    [Fact]
    public void Languages_are_found_from_the_translation_files()
    {
        // English plus one language per Strings.<code>.resx, so a new language needs no change here.
        var translations = Directory.GetFiles(TranslationFileTests.LocalizationFolder, "Strings.*.resx")
            .Select(file => Path.GetFileNameWithoutExtension(file)["Strings.".Length..]);
        Assert.Equal(translations.Append("en").Order(), Localizer.Languages.Select(l => l.Code).Order());

        // Each language in its own name, sorted by that name.
        var names = Localizer.Languages.Select(l => l.Name).ToList();
        Assert.Equal(names.Order(StringComparer.InvariantCultureIgnoreCase), names);
        Assert.Contains(Localizer.Languages, l => l is { Code: "nl", Name: "Nederlands" });
        Assert.Contains(Localizer.Languages, l => l is { Code: "de", Name: "Deutsch" });
        Assert.Contains(Localizer.Languages, l => l is { Code: "en", Name: "English" });
    }

    [Theory]
    [InlineData("de", "nl-NL", "de")]          // the saved choice wins
    [InlineData(null, "nl-NL", "nl")]          // otherwise the system language
    [InlineData(null, "de-AT", "de")]          // also for a regional variant
    [InlineData(null, "nl-BE", "nl")]
    [InlineData(null, "ja-JP", "en")]          // a language the app does not have: English
    [InlineData("xx", "de-DE", "de")]          // a saved language that no longer exists
    [InlineData(null, "", "en")]               // invariant culture
    public void Start_language(string? saved, string system, string expected)
    {
        Assert.Equal(expected, Localizer.ChooseStartLanguage(saved, CultureInfo.GetCultureInfo(system)));
    }

    [Fact]
    public void Missing_translation_falls_back_to_english_and_unknown_keys_are_visible()
    {
        Localizer.Instance.SetLanguage("nl");
        Assert.Equal("Opslaan", L.Get("Toolbar_Save"));
        Assert.Equal("[No_Such_Key]", L.Get("No_Such_Key"));
    }

    [AvaloniaFact]
    public void Switching_the_language_updates_the_open_window_at_once()
    {
        Localizer.Instance.SetLanguage("nl");
        string? remembered = null;
        var viewModel = new MainWindowViewModel(new MemoryStore(), language => remembered = language);
        var window = new MainWindow { DataContext = viewModel };
        window.Show();
        Button SaveButton() => window.GetVisualDescendants().OfType<Button>().Single(b => b.Command == viewModel.SaveCommand);
        TextBlock Conductor() => window.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text is "Dirigent" or "Conductor");

        Assert.Equal("Opslaan", SaveButton().Content);
        Assert.Equal("Nieuwe opstelling", viewModel.ArrangementName);

        viewModel.SelectedLanguage = Localizer.Find("en");
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("en", remembered);
        Assert.Equal("Save", SaveButton().Content);
        Assert.Equal("Conductor", Conductor().Text);
        Assert.Equal("New arrangement", viewModel.ArrangementName);
        Assert.Equal("Symphony orchestra", viewModel.SelectedOrchestraTypeChoice.Name);
        Assert.Equal("0 of 0 musicians seated · 0 of 68 chairs occupied", viewModel.SeatingSummary);
        Assert.Equal("The language is now English.", viewModel.StatusMessage);

        window.Close();
    }

    [AvaloniaFact]
    public void Instruments_follow_the_language_and_custom_instruments_keep_their_name()
    {
        Localizer.Instance.SetLanguage("nl");
        var viewModel = new MainWindowViewModel(new MemoryStore());
        var custom = new Instrument { Id = StandardInstruments.CustomIdPrefix + "1", Name = "Doedelzak", Abbreviation = "Dz" };
        viewModel.Catalog.Add(custom);
        viewModel.NewMusicianName = "Anna";
        viewModel.NewMusicianInstrument = viewModel.Catalog.Find(StandardInstruments.Trumpet);
        viewModel.AddMusicianCommand.Execute(null);
        var window = new MainWindow { DataContext = viewModel };
        window.Show();
        string[] Texts() => window.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text ?? "").ToArray();

        var violin = viewModel.Chairs.First(c => c.Instrument.Id == StandardInstruments.Violin);
        Assert.StartsWith("Vl", violin.Label);
        Assert.Contains("Trompet", Texts());          // musician list
        Assert.Contains("Viool", Texts());            // the instrument pickers

        viewModel.SelectedLanguage = Localizer.Find("de");
        Dispatcher.UIThread.RunJobs();

        Assert.StartsWith("Vl", violin.Label);
        Assert.StartsWith("Violine", violin.ToolTip);
        Assert.EndsWith("– frei", violin.ToolTip);
        Assert.Contains("Trompete", Texts());
        Assert.Contains("Violine", Texts());
        Assert.DoesNotContain("Viool", Texts());
        Assert.Equal("Doedelzak", custom.Name);

        viewModel.SelectedLanguage = Localizer.Find("en");
        Dispatcher.UIThread.RunJobs();

        Assert.StartsWith("Vn", violin.Label);
        Assert.Equal("Trumpet", viewModel.Musicians.Single().InstrumentName);
        Assert.Contains("Violin", Texts());

        // The model in Shared, also used by the API, is not changed by the app.
        Assert.Equal("Violin", StandardInstruments.All.First(i => i.Id == StandardInstruments.Violin).Name);
        window.Close();
    }

    [AvaloniaFact]
    public void Own_arrangement_name_is_kept_and_undo_follows_the_language()
    {
        Localizer.Instance.SetLanguage("nl");
        var viewModel = new MainWindowViewModel(new MemoryStore())
        {
            ArrangementName = "Voorjaarsconcert",
            NewMusicianName = "Anna",
        };
        viewModel.NewMusicianInstrument = viewModel.Catalog.Find(StandardInstruments.Clarinet);
        viewModel.AddMusicianCommand.Execute(null);
        Assert.Equal("Maak ongedaan: Anna toevoegen (Ctrl+Z)", viewModel.UndoToolTip);

        viewModel.SelectedLanguage = Localizer.Find("de");

        Assert.Equal("Voorjaarsconcert", viewModel.ArrangementName);
        Assert.Equal("Rückgängig: Anna hinzufügen (Strg+Z)", viewModel.UndoToolTip);
        viewModel.UndoCommand.Execute(null);
        Assert.Equal("Rückgängig gemacht: Anna hinzufügen.", viewModel.StatusMessage);
    }
}
