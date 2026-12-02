using OrchestraSeating.Shared.Models;

namespace OrchestraSeating.Desktop.Services;

/// <summary>
/// Names of enum values as shown to the user. For now these are the Dutch names the app has
/// always shown; they move to the translation files when the app becomes multilingual.
/// </summary>
public static class DisplayNames
{
    public static string Of(OrchestraType type) => type switch
    {
        OrchestraType.SymphonyOrchestra => "Symfonieorkest",
        OrchestraType.ConcertBand => "Harmonieorkest",
        OrchestraType.FanfareBand => "Fanfareorkest",
        OrchestraType.BrassBand => "Brassband",
        OrchestraType.BigBand => "Bigband",
        _ => type.ToString(),
    };

    public static string Of(InstrumentGroup group) => group switch
    {
        InstrumentGroup.Strings => "Strijkers",
        InstrumentGroup.Woodwinds => "Houtblazers",
        InstrumentGroup.Saxophones => "Saxofoons",
        InstrumentGroup.Brass => "Koper",
        InstrumentGroup.Percussion => "Slagwerk",
        InstrumentGroup.RhythmSection => "Ritmesectie",
        InstrumentGroup.Other => "Overig",
        _ => group.ToString(),
    };
}
