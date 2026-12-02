using System.Globalization;
using Avalonia.Data.Converters;
using OrchestraSeating.Desktop.Services;
using OrchestraSeating.Shared.Models;

namespace OrchestraSeating.Desktop.Views;

/// <summary>Shows an enum value (orchestra type, instrument group) by its display name.</summary>
public sealed class DisplayNameConverter : IValueConverter
{
    public static readonly DisplayNameConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        OrchestraType type => DisplayNames.Of(type),
        InstrumentGroup group => DisplayNames.Of(group),
        _ => value?.ToString(),
    };

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
