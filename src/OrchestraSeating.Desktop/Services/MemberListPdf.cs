using OrchestraSeating.Desktop.Localization;
using OrchestraSeating.Desktop.ViewModels;
using SkiaSharp;

namespace OrchestraSeating.Desktop.Services;

/// <summary>
/// Puts the member list (number, instrument, part and name) on A4 pages (portrait) in a PDF,
/// in a monospace font so the columns line up neatly.
/// </summary>
public static class MemberListPdf
{
    // Sizes in PDF points (1/72 inch).
    private const float PageWidth = 595;
    private const float PageHeight = 842;
    private const float Margin = 50;
    private const float TitleSize = 18;
    private const float TextSize = 10;
    private const float FooterSize = 9;
    private const float LineHeight = TextSize * 1.4f;

    // Longer instrument names (e.g. "Mallets (xylofoon, marimba, …)") are shortened.
    private const int MaxInstrumentWidth = 20;

    private const string ColumnGap = "  ";

    // The first font that exists on this computer and is monospace wins.
    private static readonly string[] MonospaceFonts =
        ["DejaVu Sans Mono", "Liberation Mono", "Noto Sans Mono", "Consolas", "Menlo", "Courier New", "monospace"];

    public static async Task WriteAsync(Stream target, IReadOnlyList<MemberListEntry> entries, string title)
    {
        using var buffer = new MemoryStream();
        var metadata = new SKDocumentPdfMetadata
        {
            Title = L.Format("MemberList_Title", title).Trim(),
            Creator = "Orkest stoelenplan",
            Creation = DateTime.Now,
        };

        using var mono = FindMonospaceFont();
        using var textFont = new SKFont(mono, TextSize);
        using var headerFont = new SKFont(SKTypeface.FromFamilyName(mono.FamilyName, SKFontStyle.Bold), TextSize);
        using var titleFont = new SKFont(SKTypeface.FromFamilyName(mono.FamilyName, SKFontStyle.Bold), TitleSize);
        using var footerFont = new SKFont(mono, FooterSize);
        using var black = new SKPaint { Color = SKColors.Black, IsAntialias = true };
        using var grey = new SKPaint { Color = new SKColor(0x66, 0x66, 0x66), IsAntialias = true };
        using var line = new SKPaint { Color = new SKColor(0xBB, 0xBB, 0xBB), StrokeWidth = 0.5f, IsAntialias = true };
        using var stripe = new SKPaint { Color = new SKColor(0xF0, 0xF0, 0xF0) };

        // Columns in characters; wide enough for the longest value, but within the page.
        var charWidth = Width("M", textFont);
        var maxChars = (int)((PageWidth - 2 * Margin) / charWidth);
        var numberWidth = Math.Max(2, entries.Count.ToString().Length);
        var partHeader = L.Get("MemberList_Part");
        var instrumentHeader = L.Get("Common_Instrument");
        var partWidth = Math.Max(partHeader.Length, entries.Select(r => r.Part.Length).DefaultIfEmpty().Max());
        var instrumentWidth = Math.Max(instrumentHeader.Length, entries.Select(r => r.Instrument.Name.Length).DefaultIfEmpty().Max());
        var fixedWidth = numberWidth + partWidth + 3 * ColumnGap.Length;
        instrumentWidth = Math.Min(instrumentWidth, MaxInstrumentWidth);
        var nameWidth = maxChars - fixedWidth - instrumentWidth;

        string Line(string number, string instrument, string part, string name) =>
            (number.PadLeft(numberWidth) + ColumnGap + Fit(instrument, instrumentWidth) + ColumnGap
             + Fit(part, partWidth) + ColumnGap + Fit(name, nameWidth)).TrimEnd();

        var header = Line("#", instrumentHeader, partHeader, L.Get("Common_Name"));
        var tableTop = Margin + TitleSize + 24;
        var tableBottom = PageHeight - Margin - FooterSize - 12;
        var linesPerPage = Math.Max(1, (int)((tableBottom - tableTop) / LineHeight) - 1);
        var pages = Math.Max(1, (entries.Count + linesPerPage - 1) / linesPerPage);
        var date = DateTime.Now.ToString(L.Get("DateFormat"), Localizer.Instance.Culture);

        using (var document = SKDocument.CreatePdf(buffer, metadata))
        {
            for (var page = 0; page < pages; page++)
            {
                var canvas = document.BeginPage(PageWidth, PageHeight);
                canvas.DrawText(metadata.Title, Margin, Margin + TitleSize, titleFont, black);

                var y = tableTop;
                canvas.DrawText(header, Margin, y, headerFont, black);
                canvas.DrawLine(Margin, y + 5, PageWidth - Margin, y + 5, line);

                var first = page * linesPerPage;
                for (var i = first; i < Math.Min(entries.Count, first + linesPerPage); i++)
                {
                    y += LineHeight;
                    if (i % 2 == 1)
                    {
                        // A light background on every other line, so a line is easy to follow.
                        canvas.DrawRect(Margin - 4, y - TextSize - 2, PageWidth - 2 * Margin + 8, LineHeight, stripe);
                    }
                    var entry = entries[i];
                    canvas.DrawText(Line((i + 1).ToString(), entry.Instrument.Name, entry.Part, entry.Name), Margin, y, textFont, black);
                }

                if (entries.Count == 0)
                {
                    canvas.DrawText(L.Get("MemberList_Empty"), Margin, y + LineHeight, textFont, grey);
                }

                var footer = L.Format("MemberList_Footer", entries.Count, date);
                canvas.DrawText(footer, Margin, PageHeight - Margin, footerFont, grey);
                var pageText = L.Format("MemberList_Page", page + 1, pages);
                canvas.DrawText(pageText, PageWidth - Margin - Width(pageText, footerFont),
                    PageHeight - Margin, footerFont, grey);

                document.EndPage();
            }
            document.Close();
        }

        buffer.Position = 0;
        await buffer.CopyToAsync(target);
    }

    /// <summary>Pads with spaces up to <paramref name="width"/>, or shortens with "…" if it is too long.</summary>
    private static string Fit(string text, int width)
        => text.Length <= width ? text.PadRight(width) : text[..(width - 1)] + "…";

    private static float Width(string text, SKFont font)
    {
        using var paint = new SKPaint { Typeface = font.Typeface, TextSize = font.Size };
        return paint.MeasureText(text);
    }

    private static SKTypeface FindMonospaceFont()
    {
        foreach (var name in MonospaceFonts)
        {
            var typeface = SKTypeface.FromFamilyName(name);
            if (typeface is not null && typeface.IsFixedPitch)
            {
                return typeface;
            }
            typeface?.Dispose();
        }
        return SKTypeface.FromFamilyName("Courier New") ?? SKTypeface.Default;
    }
}
