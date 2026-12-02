using System.Text.Json;
using System.Text.Json.Serialization;

namespace OrchestraSeating.Shared.Storage;

public static class ArrangementJson
{
    /// <summary>
    /// Shared JSON settings for files and the API, so both use the same format (camelCase,
    /// enums as readable text instead of numbers).
    /// </summary>
    public static readonly JsonSerializerOptions Options = CreateOptions();

    public static void Configure(JsonSerializerOptions options)
    {
        options.WriteIndented = true;
        options.Converters.Add(new JsonStringEnumConverter());
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        Configure(options);
        return options;
    }
}
