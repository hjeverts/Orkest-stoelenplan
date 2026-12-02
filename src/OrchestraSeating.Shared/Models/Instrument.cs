using System.Text.Json.Serialization;

namespace OrchestraSeating.Shared.Models;

public enum InstrumentGroup
{
    [JsonStringEnumMemberName("Strijkers")]
    Strings,

    [JsonStringEnumMemberName("Houtblazers")]
    Woodwinds,

    [JsonStringEnumMemberName("Saxofoons")]
    Saxophones,

    [JsonStringEnumMemberName("Koper")]
    Brass,

    [JsonStringEnumMemberName("Slagwerk")]
    Percussion,

    [JsonStringEnumMemberName("Ritmesectie")]
    RhythmSection,

    [JsonStringEnumMemberName("Overig")]
    Other,
}

/// <summary>
/// An instrument that chairs and musicians belong to. The standard instruments are in
/// <see cref="StandardInstruments"/>; users can add custom instruments.
/// </summary>
public sealed class Instrument
{
    /// <summary>Fixed key that chairs and musicians use to refer to the instrument.</summary>
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("naam")]
    public string Name { get; set; } = "";

    /// <summary>Short label that fits on a chair in the plan, e.g. "Kl" or "A.sax".</summary>
    [JsonPropertyName("afkorting")]
    public string Abbreviation { get; set; } = "";

    [JsonPropertyName("groep")]
    public InstrumentGroup Group { get; set; } = InstrumentGroup.Other;

    /// <summary>Chair background colour as a hex code; light enough for black text.</summary>
    [JsonPropertyName("kleur")]
    public string Color { get; set; } = "#DDDDDD";

    public override string ToString() => Name;
}
