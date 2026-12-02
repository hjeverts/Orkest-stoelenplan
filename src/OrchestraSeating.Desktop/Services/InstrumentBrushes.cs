using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace OrchestraSeating.Desktop.Services;

public static class InstrumentBrushes
{
    private static readonly IBrush Fallback = new ImmutableSolidColorBrush(Color.Parse("#DDDDDD"));
    private static readonly Dictionary<string, IBrush> Cache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Colours to choose from for custom instruments: light enough to read black text on and
    /// easy to tell apart.
    /// </summary>
    public static IReadOnlyList<string> Palette { get; } =
    [
        "#F4A6A6", "#F7C3A1", "#FFE08A", "#D9EBA0", "#A8D8B0", "#9FD3C7",
        "#A9CCE8", "#B7C4F2", "#D2B8EE", "#F2C6DE", "#E6C8B0", "#C9CED6",
    ];

    /// <summary>Brush for an instrument's hex colour; unusable values become grey.</summary>
    public static IBrush Get(string hex)
    {
        if (Cache.TryGetValue(hex, out var brush))
        {
            return brush;
        }

        brush = Color.TryParse(hex, out var color) ? new ImmutableSolidColorBrush(color) : Fallback;
        Cache[hex] = brush;
        return brush;
    }
}
