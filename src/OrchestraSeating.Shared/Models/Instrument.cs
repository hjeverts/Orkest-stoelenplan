using System.Text.Json.Serialization;

namespace OrchestraSeating.Shared.Models;

/// <summary>Instrument groups, in the order they appear in pickers.</summary>
public enum InstrumentGroup
{
    Strings,
    Woodwinds,
    Saxophones,
    Brass,
    Percussion,
    RhythmSection,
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

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    /// <summary>Short label that fits on a chair in the plan, e.g. "Kl" or "A.sax".</summary>
    [JsonPropertyName("abbreviation")]
    public string Abbreviation { get; set; } = "";

    [JsonPropertyName("group")]
    public InstrumentGroup Group { get; set; } = InstrumentGroup.Other;

    /// <summary>Chair background colour as a hex code; light enough for black text.</summary>
    [JsonPropertyName("color")]
    public string Color { get; set; } = "#DDDDDD";

    public override string ToString() => Name;
}
