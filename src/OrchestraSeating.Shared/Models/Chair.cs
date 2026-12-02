using System.Text.Json.Serialization;

namespace OrchestraSeating.Shared.Models;

/// <summary>
/// One chair on the stage. <see cref="X"/> and <see cref="Y"/> are the centre of the chair
/// in stage coordinates (see <see cref="Arrangement.StageWidth"/>/<see cref="Arrangement.StageHeight"/>).
/// </summary>
public sealed class Chair
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [JsonPropertyName("instrumentId")]
    public string InstrumentId { get; set; } = "";

    /// <summary>Optional part, e.g. "1", "2", "Solo" or "Rep"; empty if it does not matter.</summary>
    [JsonPropertyName("partij")]
    public string Part { get; set; } = "";

    [JsonPropertyName("x")]
    public double X { get; set; }

    [JsonPropertyName("y")]
    public double Y { get; set; }

    /// <summary>The musician sitting on this chair, or <c>null</c> if the chair is still empty.</summary>
    [JsonPropertyName("musicusId")]
    public Guid? MusicianId { get; set; }
}
