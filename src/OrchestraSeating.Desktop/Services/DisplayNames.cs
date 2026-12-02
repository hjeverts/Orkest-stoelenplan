using OrchestraSeating.Desktop.Localization;
using OrchestraSeating.Shared.Models;

namespace OrchestraSeating.Desktop.Services;

/// <summary>Names of enum values as shown to the user, in the chosen language.</summary>
public static class DisplayNames
{
    public static string Of(OrchestraType type) => L.Get($"OrchestraType_{type}");

    /// <summary>The orchestra type as it reads inside a sentence, e.g. "a brass band".</summary>
    public static string InSentence(OrchestraType type) => L.Get($"OrchestraType_{type}_InSentence");

    public static string Of(InstrumentGroup group) => L.Get($"InstrumentGroup_{group}");
}
