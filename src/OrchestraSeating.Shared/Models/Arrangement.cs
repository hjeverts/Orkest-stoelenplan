using System.Text.Json.Serialization;
using OrchestraSeating.Shared.Storage;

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

    /// <summary>
    /// Version of the file format, always the current one when written. Reading files of
    /// other versions goes through <see cref="SeatingFile"/>, which looks at this first.
    /// </summary>
    [JsonPropertyName("formatVersion")]
    [JsonPropertyOrder(-1)]
    public int FormatVersion => SeatingFile.CurrentVersion;

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("musicians")]
    public List<Musician> Musicians { get; set; } = [];

    [JsonPropertyName("chairs")]
    public List<Chair> Chairs { get; set; } = [];

    /// <summary>
    /// Custom (non-standard) instruments used in this arrangement. This keeps an arrangement
    /// usable on another computer that does not know those instruments yet.
    /// </summary>
    [JsonPropertyName("customInstruments")]
    public List<Instrument> CustomInstruments { get; set; } = [];
}
