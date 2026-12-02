using Avalonia;
using Avalonia.Skia.Helpers;
using OrchestraSeating.Desktop.Localization;
using SkiaSharp;

namespace OrchestraSeating.Desktop.Services;

/// <summary>Puts the stage as shown on screen on an A4 page (landscape) in a PDF.</summary>
public static class SeatingPlanPdf
{
    // Sizes in PDF points (1/72 inch).
    private const float PageWidth = 842;
    private const float PageHeight = 595;
    private const float Margin = 36;
    private const float TitleSize = 20;
    private const float FooterSize = 10;

    public static async Task WriteAsync(Stream target, Visual stage, string title, string caption)
    {
        // Record the stage as an SKPicture first: that keeps everything vector (sharp text)
        // and lets us scale and position it freely on the page.
        var size = stage.Bounds.Size;
        using var recorder = new SKPictureRecorder();
        var recordingCanvas = recorder.BeginRecording(SKRect.Create((float)size.Width, (float)size.Height));
        await DrawingContextHelper.RenderAsync(recordingCanvas, stage);
        using var picture = recorder.EndRecording();

        using var buffer = new MemoryStream();
        var metadata = new SKDocumentPdfMetadata
        {
            Title = title,
            Creator = "Orkest stoelenplan",
            Creation = DateTime.Now,
        };
        using (var document = SKDocument.CreatePdf(buffer, metadata))
        {
            var canvas = document.BeginPage(PageWidth, PageHeight);

            using var text = new SKPaint { Color = SKColors.Black, IsAntialias = true };
            using var titleFont = new SKFont(SKTypeface.FromFamilyName(null, SKFontStyle.Bold), TitleSize);
            using var footerFont = new SKFont(SKTypeface.Default, FooterSize);
            canvas.DrawText(title, Margin, Margin + TitleSize, titleFont, text);

            // Stage as large as possible, centred horizontally, between the title and the footer.
            var area = new SKRect(Margin, Margin + TitleSize + 14, PageWidth - Margin, PageHeight - Margin - FooterSize - 10);
            var scale = (float)Math.Min(area.Width / size.Width, area.Height / size.Height);
            var placement = SKMatrix.CreateScale(scale, scale)
                .PostConcat(SKMatrix.CreateTranslation(area.Left + (area.Width - (float)size.Width * scale) / 2, area.Top));
            canvas.DrawPicture(picture, ref placement);

            text.Color = new SKColor(0x55, 0x55, 0x55);
            var date = DateTime.Now.ToString(L.Get("DateFormat"), Localizer.Instance.Culture);
            canvas.DrawText($"{caption} · {date}", Margin, PageHeight - Margin, footerFont, text);

            document.EndPage();
            document.Close();
        }

        buffer.Position = 0;
        await buffer.CopyToAsync(target);
    }
}
