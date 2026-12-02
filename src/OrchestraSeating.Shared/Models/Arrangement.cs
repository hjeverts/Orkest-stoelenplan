using System.Text.Json.Serialization;

namespace OrchestraSeating.Shared.Models;

/// <summary>
/// A complete seating arrangement: which musicians take part and where the chairs are.
/// </summary>
public sealed class Arrangement
{
    public const double StageWidth = 1200;
    public const double StageHeight = 700;

    /// <summary>Position of the conductor: bottom centre of the stage; the audience sits "below" the plan.</summary>
    public const double ConductorX = StageWidth / 2;
    public const double ConductorY = StageHeight - 60;

    [JsonPropertyName("naam")]
    public string Name { get; set; } = "";

    [JsonPropertyName("musici")]
    public List<Musician> Musicians { get; set; } = [];

    [JsonPropertyName("stoelen")]
    public List<Chair> Chairs { get; set; } = [];

    /// <summary>
    /// Custom (non-standard) instruments used in this arrangement. This keeps an arrangement
    /// usable on another computer that does not know those instruments yet.
    /// </summary>
    [JsonPropertyName("eigenInstrumenten")]
    public List<Instrument> CustomInstruments { get; set; } = [];
}
