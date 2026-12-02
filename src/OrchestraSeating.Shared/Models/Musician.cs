using System.Text.Json.Serialization;

namespace OrchestraSeating.Shared.Models;

public sealed class Musician
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    // JSON names are still the Dutch ones of file format 1; format 2 (English) follows in a later step.
    [JsonPropertyName("naam")]
    public string Name { get; set; } = "";

    [JsonPropertyName("instrumentId")]
    public string InstrumentId { get; set; } = "";
}
