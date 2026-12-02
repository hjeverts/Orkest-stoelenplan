using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace OrchestraSeating.Shared.Storage;

public static class ArrangementJson
{
    /// <summary>
    /// Shared JSON settings for files and the API, so both use the same format: camelCase
    /// names, enums as readable camelCase text, and names with accents written as they are
    /// (e.g. "Zoë" instead of "Zoë").
    /// </summary>
    public static readonly JsonSerializerOptions Options = CreateOptions();

    public static void Configure(JsonSerializerOptions options)
    {
        options.WriteIndented = true;
        options.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        Configure(options);
        return options;
    }
}
