using System.Text;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using OrchestraSeating.Desktop.Localization;
using OrchestraSeating.Desktop.Services;
using OrchestraSeating.Desktop.Views;

namespace OrchestraSeating.Tests;

/// <summary>Both PDFs can be made in every language. With ORKEST_SCREENSHOTS set, they are saved there too.</summary>
[Collection(LanguageCollection.Name)]
public class PdfTests
{
    [AvaloniaTheory]
    [MemberData(nameof(TextFitTests.Languages), MemberType = typeof(TextFitTests))]
    public async Task Seating_plan_and_member_list(string language)
    {
        Localizer.Instance.SetLanguage(language);
        var viewModel = DemoArrangement.Create(L.Get("Main_DefaultName"));
        var window = new MainWindow { DataContext = viewModel };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var seatingPlan = new MemoryStream();
        await SeatingPlanPdf.WriteAsync(seatingPlan, window.FindControl<Control>("Stage")!, viewModel.ArrangementName, viewModel.SeatingSummary);
        var memberList = new MemoryStream();
        await MemberListPdf.WriteAsync(memberList, viewModel.MemberList(), viewModel.ArrangementName);
        window.Close();

        AssertPdf(seatingPlan.ToArray(), pages: 1);
        AssertPdf(memberList.ToArray(), pages: 1);

        if (Environment.GetEnvironmentVariable("ORKEST_SCREENSHOTS") is { Length: > 0 } folder)
        {
            Directory.CreateDirectory(folder);
            await File.WriteAllBytesAsync(Path.Combine(folder, $"seating-plan.{language}.pdf"), seatingPlan.ToArray());
            await File.WriteAllBytesAsync(Path.Combine(folder, $"member-list.{language}.pdf"), memberList.ToArray());
        }
    }

    private static void AssertPdf(byte[] pdf, int pages)
    {
        var text = Encoding.Latin1.GetString(pdf);
        Assert.StartsWith("%PDF-", text);
        Assert.Contains("%%EOF", text);
        Assert.Equal(pages, CountOccurrences(text, "/Type /Page\n") + CountOccurrences(text, "/Type /Page\r") + CountOccurrences(text, "/Type /Page>>") + CountOccurrences(text, "/Type /Page "));
    }

    private static int CountOccurrences(string text, string value)
    {
        var count = 0;
        for (var i = text.IndexOf(value, StringComparison.Ordinal); i >= 0; i = text.IndexOf(value, i + 1, StringComparison.Ordinal))
        {
            count++;
        }
        return count;
    }
}
