using System.Text.RegularExpressions;
using System.Xml.Linq;
using OrchestraSeating.Shared.Models;

namespace OrchestraSeating.Tests;

/// <summary>Checks the translation files (src/OrchestraSeating.Desktop/Localization/Strings*.resx) against each other and the code.</summary>
public partial class TranslationFileTests
{
    /// <summary>Languages that ship complete; other languages may leave texts out (they are shown in English).</summary>
    private static readonly string[] CompleteLanguages = ["nl", "de"];

    private static readonly string Desktop = Path.Combine(RepositoryRoot(), "src", "OrchestraSeating.Desktop");
    internal static readonly string LocalizationFolder = Path.Combine(Desktop, "Localization");

    private static string RepositoryRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "OrchestraSeating.slnx")))
        {
            folder = folder.Parent;
        }
        return folder?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    private static Dictionary<string, string> Read(string file) => XDocument.Load(file).Root!
        .Elements("data")
        .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");

    private static Dictionary<string, string> English => Read(Path.Combine(LocalizationFolder, "Strings.resx"));

    public static TheoryData<string> Translations()
    {
        var data = new TheoryData<string>();
        foreach (var file in Directory.EnumerateFiles(LocalizationFolder, "Strings.*.resx"))
        {
            data.Add(Path.GetFileName(file));
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(Translations))]
    public void Translations_only_have_keys_that_exist_in_english(string file)
    {
        var unknown = Read(Path.Combine(LocalizationFolder, file)).Keys.Except(English.Keys).ToList();
        Assert.True(unknown.Count == 0, $"{file} has keys that Strings.resx does not have: {string.Join(", ", unknown)}");
    }

    [Theory]
    [MemberData(nameof(Translations))]
    public void Translations_use_the_same_placeholders(string file)
    {
        var english = English;
        foreach (var (key, text) in Read(Path.Combine(LocalizationFolder, file)))
        {
            Assert.True(Placeholders(english[key]).SetEquals(Placeholders(text)),
                $"{file}, {key}: \"{text}\" must use the placeholders of \"{english[key]}\".");
        }
    }

    [Theory]
    [MemberData(nameof(Translations))]
    public void Translations_are_not_empty(string file)
    {
        foreach (var (key, text) in Read(Path.Combine(LocalizationFolder, file)))
        {
            Assert.False(string.IsNullOrWhiteSpace(text), $"{file}, {key} is empty; leave the key out to show English instead.");
        }
    }

    [Fact]
    public void Shipped_languages_are_complete()
    {
        foreach (var language in CompleteLanguages)
        {
            var missing = English.Keys.Except(Read(Path.Combine(LocalizationFolder, $"Strings.{language}.resx")).Keys).ToList();
            Assert.True(missing.Count == 0, $"Strings.{language}.resx misses: {string.Join(", ", missing)}");
        }
    }

    [Fact]
    public void Every_key_the_code_uses_exists_and_every_key_is_used()
    {
        var used = UsedKeys();
        var english = English.Keys.ToHashSet();

        var missing = used.Except(english).Order().ToList();
        Assert.True(missing.Count == 0, $"Used in the code but not in Strings.resx: {string.Join(", ", missing)}");

        var unused = english.Except(used).Order().ToList();
        Assert.True(unused.Count == 0, $"In Strings.resx but not used: {string.Join(", ", unused)}");
    }

    [Fact]
    public void English_instrument_texts_match_the_standard_instruments()
    {
        // The model in Shared (also used by the API) and the app show the same English names.
        var english = English;
        foreach (var instrument in StandardInstruments.All)
        {
            Assert.Equal(instrument.Name, english[$"Instrument_{instrument.Id}"]);
            Assert.Equal(instrument.Abbreviation, english[$"Instrument_{instrument.Id}_Abbreviation"]);
        }
    }

    [Fact]
    public void Instrument_abbreviations_fit_on_a_chair()
    {
        foreach (var file in Directory.EnumerateFiles(LocalizationFolder, "Strings*.resx"))
        {
            foreach (var (key, text) in Read(file).Where(e => e.Key.EndsWith("_Abbreviation")))
            {
                Assert.True(text.Length <= 5, $"{Path.GetFileName(file)}, {key}: \"{text}\" is longer than 5 characters.");
            }
        }
    }

    [Fact]
    public void Date_formats_work()
    {
        foreach (var file in Directory.EnumerateFiles(LocalizationFolder, "Strings*.resx"))
        {
            if (Read(file).TryGetValue("DateFormat", out var format))
            {
                Assert.NotEmpty(new DateTime(2026, 12, 2).ToString(format));
            }
        }
    }

    /// <summary>Keys in L.Get/L.Format calls and {l:Tr …} in XAML, plus the keys made from enum values.</summary>
    private static HashSet<string> UsedKeys()
    {
        var keys = new HashSet<string>();
        foreach (var file in Directory.EnumerateFiles(Desktop, "*.*", SearchOption.AllDirectories)
                     .Where(f => f.EndsWith(".cs") || f.EndsWith(".axaml"))
                     .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                                 && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")))
        {
            var text = File.ReadAllText(file);
            keys.UnionWith(CodeKey().Matches(text).Select(m => m.Groups[1].Value));
            keys.UnionWith(XamlKey().Matches(text).Select(m => m.Groups[1].Value));
        }

        // Made from enum values: L.Get($"OrchestraType_{type}") and the like.
        foreach (var type in Enum.GetValues<OrchestraType>())
        {
            keys.Add($"OrchestraType_{type}");
            keys.Add($"OrchestraType_{type}_InSentence");
        }
        foreach (var instrument in StandardInstruments.All)
        {
            keys.Add($"Instrument_{instrument.Id}");
            keys.Add($"Instrument_{instrument.Id}_Abbreviation");
        }
        foreach (var group in Enum.GetValues<InstrumentGroup>())
        {
            keys.Add($"InstrumentGroup_{group}");
            if (group != InstrumentGroup.Other)
            {
                keys.Add($"NextTo_{group}");
            }
        }
        return keys;
    }

    private static HashSet<string> Placeholders(string text) => Placeholder().Matches(text).Select(m => m.Value).ToHashSet();

    [GeneratedRegex("""L\.(?:Get|Format)\("([A-Za-z0-9_]+)"[,)]""")]
    private static partial Regex CodeKey();

    [GeneratedRegex("""\{l:Tr ([A-Za-z0-9_]+)\}""")]
    private static partial Regex XamlKey();

    [GeneratedRegex(@"\{\d+(?:[,:][^}]*)?\}")]
    private static partial Regex Placeholder();
}
