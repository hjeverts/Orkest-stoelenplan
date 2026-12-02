using System.Text.Json.Serialization;

namespace OrchestraSeating.Shared.Models;

public sealed class Musician
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("instrumentId")]
    public string InstrumentId { get; set; } = "";
}
