using System.ComponentModel;
using System.Globalization;
using System.Resources;

namespace OrchestraSeating.Desktop.Localization;

/// <summary>A language the app is translated into, shown by its own name ("Deutsch", "Nederlands", …).</summary>
public sealed record LanguageOption(string Code, string Name)
{
    public override string ToString() => Name;
}

/// <summary>
/// The texts of the app in the chosen language, from <c>Localization/Strings*.resx</c>.
/// <c>Strings.resx</c> is English and holds every text; <c>Strings.&lt;language&gt;.resx</c>
/// holds the translations, and a text missing there is shown in English. The available
/// languages are found at build time (see <c>Languages.g.cs</c> in the project file), so adding
/// a language only takes a new .resx file.
/// <para>
/// Switching the language takes effect at once: XAML binds to the indexer (see
/// <see cref="TrExtension"/>) and is notified, and code that keeps texts listens to
/// <see cref="LanguageChanged"/>.
/// </para>
/// </summary>
public sealed class Localizer : INotifyPropertyChanged
{
    /// <summary>The language of <c>Strings.resx</c>, used when nothing else fits.</summary>
    public const string BaseLanguage = "en";

    public static Localizer Instance { get; } = new();

    private static readonly ResourceManager Resources =
        new("OrchestraSeating.Desktop.Localization.Strings", typeof(Localizer).Assembly);

    private CultureInfo _culture = CultureInfo.GetCultureInfo(BaseLanguage);

    private Localizer()
    {
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Raised after the language changed, for texts that code has put together.</summary>
    public event EventHandler? LanguageChanged;

    /// <summary>All languages, each in its own name, sorted by that name.</summary>
    public static IReadOnlyList<LanguageOption> Languages { get; } = LanguageList.Codes
        .Prepend(BaseLanguage)
        .Distinct()
        .Select(code => new LanguageOption(code, NativeName(code)))
        .OrderBy(l => l.Name, StringComparer.InvariantCultureIgnoreCase)
        .ToList();

    public CultureInfo Culture => _culture;

    public string Language => _culture.Name;

    /// <summary>The text for <paramref name="key"/>; used by bindings as <c>[Key]</c>.</summary>
    public string this[string key] => Get(key);

    public string Get(string key) => Resources.GetString(key, _culture) ?? $"[{key}]";

    public string Format(string key, params object?[] args) => string.Format(_culture, Get(key), args);

    /// <summary>
    /// The language to start with: the saved choice if the app has it, otherwise the language
    /// of the system if the app has it, otherwise English.
    /// </summary>
    public static string ChooseStartLanguage(string? saved, CultureInfo system)
    {
        if (Find(saved) is { } chosen)
        {
            return chosen.Code;
        }
        return (Find(system.Name) ?? Find(system.TwoLetterISOLanguageName))?.Code ?? BaseLanguage;
    }

    /// <summary>The available language for a code like "de", "de-AT" or "NL", if there is one.</summary>
    public static LanguageOption? Find(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }
        return Languages.FirstOrDefault(l => l.Code.Equals(code, StringComparison.OrdinalIgnoreCase))
               ?? Languages.FirstOrDefault(l => l.Code.Equals(code.Split('-', '_')[0], StringComparison.OrdinalIgnoreCase));
    }

    public void SetLanguage(string code)
    {
        var language = Find(code)?.Code ?? BaseLanguage;
        if (language == _culture.Name)
        {
            return;
        }

        _culture = CultureInfo.GetCultureInfo(language);
        CultureInfo.CurrentUICulture = _culture;
        CultureInfo.DefaultThreadCurrentUICulture = _culture;

        // Tells bindings to the indexer that every text changed: Avalonia listens for "Item",
        // other binding systems for "Item[]".
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item"));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Culture)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Language)));
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    private static string NativeName(string code)
    {
        var name = CultureInfo.GetCultureInfo(code).NativeName;
        return name.Length == 0 ? code : char.ToUpper(name[0], CultureInfo.GetCultureInfo(code)) + name[1..];
    }
}

/// <summary>Short way to get a text in code: <c>L.Get("Toolbar_Save")</c>, <c>L.Format("Save_Done", name)</c>.</summary>
public static class L
{
    public static string Get(string key) => Localizer.Instance.Get(key);

    public static string Format(string key, params object?[] args) => Localizer.Instance.Format(key, args);
}
