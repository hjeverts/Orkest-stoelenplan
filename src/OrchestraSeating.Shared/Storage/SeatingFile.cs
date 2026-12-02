using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using OrchestraSeating.Shared.Models;

namespace OrchestraSeating.Shared.Storage;

/// <summary>What kind of data a seating plan file holds.</summary>
public enum SeatingFileKind
{
    /// <summary>One arrangement: a saved or exported seating plan.</summary>
    Arrangement,

    /// <summary>The list of custom instruments (<c>instruments.json</c>).</summary>
    Instruments,
}

/// <summary>Why a file could not be read.</summary>
public enum SeatingFileError
{
    /// <summary>Not JSON, or JSON that is not a seating plan.</summary>
    Invalid,

    /// <summary>Written by a newer version of the app, with a file format this version does not know.</summary>
    TooNew,
}

public sealed class SeatingFileException(SeatingFileError error, string message, Exception? inner = null)
    : Exception(message, inner)
{
    public SeatingFileError Error { get; } = error;
}

/// <summary>The custom instruments as stored in <c>instruments.json</c>.</summary>
public sealed class InstrumentList
{
    [JsonPropertyName("formatVersion")]
    [JsonPropertyOrder(-1)]
    public int FormatVersion => SeatingFile.CurrentVersion;

    [JsonPropertyName("instruments")]
    public List<Instrument> Instruments { get; set; } = [];
}

/// <summary>A file's contents after reading, converted to the current format if needed.</summary>
/// <param name="Version">The file format the file was in; lower than <see cref="SeatingFile.CurrentVersion"/> means it was converted.</param>
public sealed record SeatingFileContents(SeatingFileKind Kind, int Version, Arrangement? Arrangement, List<Instrument>? Instruments)
{
    public bool WasConverted => Version < SeatingFile.CurrentVersion;
}

/// <summary>
/// Reads and writes seating plan files. Every file the app writes starts with its
/// <c>formatVersion</c>; reading looks at that number first and brings older files up to the
/// current format one step at a time, so a file of any older version can always be read.
/// <list type="bullet">
///   <item>format 1 (up to app version 1.2): Dutch field names and instrument ids, no version number;</item>
///   <item>format 2 (from app version 1.3): English, with <c>formatVersion</c>.</item>
/// </list>
/// To change the format: raise <see cref="CurrentVersion"/>, add a step to <see cref="Upgrades"/>
/// that turns the JSON of the previous version into the new one, and add a test with a file
/// written by the previous version.
/// </summary>
public static class SeatingFile
{
    public const int CurrentVersion = 2;

    /// <summary>
    /// <c>Upgrades[n]</c> turns the JSON of format <c>n</c> into the JSON of format <c>n + 1</c>.
    /// Each step only knows those two formats, never the current model classes.
    /// </summary>
    private static readonly Dictionary<int, Func<JsonNode, JsonNode>> Upgrades = new()
    {
        [1] = FormatV1.ToVersion2,
    };

    public static SeatingFileContents Read(string json)
    {
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(json);
        }
        catch (JsonException ex)
        {
            throw new SeatingFileException(SeatingFileError.Invalid, "The file is not valid JSON.", ex);
        }

        var version = VersionOf(root);
        if (version > CurrentVersion)
        {
            throw new SeatingFileException(SeatingFileError.TooNew,
                $"The file has format version {version}; this version of the app reads up to version {CurrentVersion}.");
        }

        try
        {
            for (var step = version; step < CurrentVersion; step++)
            {
                root = Upgrades[step](root!);
            }
            return ReadCurrent(root!.AsObject(), version);
        }
        catch (JsonException ex)
        {
            throw new SeatingFileException(SeatingFileError.Invalid, "The file is not a valid seating plan: " + ex.Message, ex);
        }
    }

    public static async Task<SeatingFileContents> ReadAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        using var reader = new StreamReader(stream);
        return Read(await reader.ReadToEndAsync(cancellationToken));
    }

    /// <summary>Reads an arrangement; any other kind of file counts as invalid.</summary>
    public static Arrangement ReadArrangement(string json)
        => Read(json) is { Arrangement: { } arrangement } ? arrangement : throw NotASeatingPlan();

    /// <summary>Reads a list of custom instruments; any other kind of file counts as invalid.</summary>
    public static List<Instrument> ReadInstruments(string json)
        => Read(json) is { Instruments: { } instruments } ? instruments : throw NotASeatingPlan();

    public static string Write(Arrangement arrangement) => JsonSerializer.Serialize(arrangement, ArrangementJson.Options);

    public static string Write(IEnumerable<Instrument> instruments)
        => JsonSerializer.Serialize(new InstrumentList { Instruments = instruments.ToList() }, ArrangementJson.Options);

    /// <summary>Writes the contents in the current format, whatever format they were read from.</summary>
    public static string Write(SeatingFileContents contents) => contents.Kind == SeatingFileKind.Arrangement
        ? Write(contents.Arrangement!)
        : Write(contents.Instruments!);

    /// <summary>
    /// The format version of a file: its <c>formatVersion</c>, or 1 for the files of version
    /// 1.2 and earlier, which had no version number yet.
    /// </summary>
    private static int VersionOf(JsonNode? root)
    {
        switch (root)
        {
            // Format 1 stored the custom instruments as a bare list.
            case JsonArray:
                return 1;
            case JsonObject obj when obj["formatVersion"] is { } node:
                return node is JsonValue value && value.GetValueKind() == JsonValueKind.Number
                       && value.TryGetValue<int>(out var version) && version >= 2
                    ? version
                    : throw NotASeatingPlan();
            case JsonObject obj when FormatV1.LooksLikeArrangement(obj):
                return 1;
            default:
                throw NotASeatingPlan();
        }
    }

    /// <summary>Reads JSON in the current format.</summary>
    private static SeatingFileContents ReadCurrent(JsonObject obj, int originalVersion)
    {
        if (obj.ContainsKey("instruments") && !obj.ContainsKey("chairs") && !obj.ContainsKey("musicians"))
        {
            var list = obj.Deserialize<InstrumentList>(ArrangementJson.Options) ?? throw NotASeatingPlan();
            return new(SeatingFileKind.Instruments, originalVersion, null, list.Instruments);
        }

        var arrangement = obj.Deserialize<Arrangement>(ArrangementJson.Options) ?? throw NotASeatingPlan();
        return new(SeatingFileKind.Arrangement, originalVersion, arrangement, null);
    }

    private static SeatingFileException NotASeatingPlan()
        => new(SeatingFileError.Invalid, "The file is not a seating plan.");
}
