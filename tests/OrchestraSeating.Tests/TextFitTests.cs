using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using OrchestraSeating.Desktop.Localization;
using OrchestraSeating.Desktop.ViewModels;
using OrchestraSeating.Desktop.Views;
using OrchestraSeating.Shared.Models;

namespace OrchestraSeating.Tests;

/// <summary>
/// Opens every window in every language, rendered like the app, and checks that no text is
/// cut off. With the environment variable ORKEST_SCREENSHOTS set to a folder, it also saves
/// screenshots of the main window there (see README).
/// </summary>
[Collection(LanguageCollection.Name)]
public class TextFitTests
{
    public static TheoryData<string> Languages()
    {
        var data = new TheoryData<string>();
        foreach (var language in Localizer.Languages)
        {
            data.Add(language.Code);
        }
        return data;
    }

    [AvaloniaTheory]
    [MemberData(nameof(Languages))]
    public void Main_window_texts_fit(string language)
    {
        Localizer.Instance.SetLanguage(language);
        var viewModel = DemoArrangement.Create(L.Get("Main_DefaultName"));
        var window = new MainWindow { DataContext = viewModel };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        SaveScreenshot(window, language);
        AssertTextsFit(window, language);

        // Every orchestra type in the picker, with its own instruments on the chairs.
        foreach (var type in Enum.GetValues<OrchestraType>())
        {
            viewModel.SelectedOrchestraType = type;
            viewModel.StandardArrangementCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();
            AssertTextsFit(window, $"{language}, {type}");
        }
        window.Close();
    }

    [AvaloniaTheory]
    [MemberData(nameof(Languages))]
    public void Dialog_texts_fit(string language)
    {
        Localizer.Instance.SetLanguage(language);
        var viewModel = DemoArrangement.Create(L.Get("Main_DefaultName"));

        var manage = new ManageInstrumentsWindow { DataContext = viewModel.CreateManageInstruments() };
        manage.Show();
        Dispatcher.UIThread.RunJobs();
        AssertTextsFit(manage, $"{language}, {nameof(ManageInstrumentsWindow)}");
        manage.Close();

        var musician = viewModel.Musicians[0];
        var edit = new EditMusicianWindow(musician.Name, viewModel.Instruments, musician.Instrument);
        edit.Show();
        Dispatcher.UIThread.RunJobs();
        AssertTextsFit(edit, $"{language}, {nameof(EditMusicianWindow)}");
        edit.Close();

        // A realistic long name; much longer names are shortened with "…" on the button.
        var nameExists = new NameExistsWindow("Voorjaarsconcert 2027", "Voorjaarsconcert 2027 (2)");
        nameExists.Show();
        Dispatcher.UIThread.RunJobs();
        AssertTextsFit(nameExists, $"{language}, {nameof(NameExistsWindow)}");
        nameExists.Close();
    }

    /// <summary>
    /// Every visible single-line text must get at least the width it needs. Texts with trimming
    /// are left out: they are meant to be shortened with "…" (and show in full elsewhere).
    /// </summary>
    private static void AssertTextsFit(Window window, string where)
    {
        var cutOff = new List<string>();
        foreach (var text in window.GetVisualDescendants().OfType<TextBlock>())
        {
            if (!text.IsEffectivelyVisible || string.IsNullOrEmpty(text.Text)
                || text.TextWrapping != TextWrapping.NoWrap || text.TextTrimming != TextTrimming.None)
            {
                continue;
            }

            var probe = new TextBlock
            {
                Text = text.Text,
                FontFamily = text.FontFamily,
                FontSize = text.FontSize,
                FontWeight = text.FontWeight,
                FontStyle = text.FontStyle,
                LetterSpacing = text.LetterSpacing,
            };
            probe.Measure(Size.Infinity);
            var needed = probe.DesiredSize.Width;
            var visible = VisibleWidth(text);
            if (visible + 1 < needed)
            {
                cutOff.Add($"\"{text.Text}\" needs {needed:0} px, has {visible:0} px");
            }
        }
        Assert.True(cutOff.Count == 0, $"{where}: text cut off:\n" + string.Join("\n", cutOff.Distinct()));
    }

    /// <summary>The width of the text block that is not clipped away by its own size or by a parent.</summary>
    private static double VisibleWidth(TextBlock text)
    {
        var width = text.Bounds.Width - text.Padding.Left - text.Padding.Right;
        Visual? child = text;
        var left = 0.0;
        // Walk up: a parent that clips to its bounds limits how much of the text shows.
        foreach (var parent in text.GetVisualAncestors())
        {
            if (child is null)
            {
                break;
            }
            left += child.Bounds.X;
            if (parent.ClipToBounds)
            {
                var start = Math.Max(left, 0);
                var end = Math.Min(left + width, parent.Bounds.Width);
                width = Math.Max(0, end - start);
                left = start;
            }
            child = parent;
        }
        return width;
    }

    private static void SaveScreenshot(Window window, string language)
    {
        if (Environment.GetEnvironmentVariable("ORKEST_SCREENSHOTS") is not { Length: > 0 } folder)
        {
            return;
        }
        Directory.CreateDirectory(folder);
        window.CaptureRenderedFrame()?.Save(Path.Combine(folder, $"main-window.{language}.png"));
    }
}
