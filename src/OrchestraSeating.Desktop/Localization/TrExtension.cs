using Avalonia.Data;
using Avalonia.Markup.Xaml;

namespace OrchestraSeating.Desktop.Localization;

/// <summary>
/// A translated text in XAML that follows a language switch: <c>Text="{l:Tr Toolbar_Save}"</c>.
/// </summary>
public sealed class TrExtension(string key) : MarkupExtension
{
    public string Key { get; set; } = key;

    public override object ProvideValue(IServiceProvider serviceProvider)
        => new Binding($"[{Key}]") { Source = Localizer.Instance, Mode = BindingMode.OneWay };
}
