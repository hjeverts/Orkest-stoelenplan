using System.Text.Json;
using System.Text.Json.Nodes;

namespace OrchestraSeating.Shared.Storage;

/// <summary>
/// File format 1, written by version 1.2 and earlier: Dutch field names, Dutch instrument ids
/// and group names, custom instrument ids starting with "eigen-", and no version number.
/// <see cref="ToVersion2"/> turns such JSON into format 2 JSON; it works on the JSON itself
/// and does not depend on the current model classes, so it stays correct when the format
/// changes again later.
/// </summary>
internal static class FormatV1
{
    /// <summary>Folder and file name of the data in format 1.</summary>
    public const string ArrangementsFolder = "opstellingen";
    public const string InstrumentsFile = "instrumenten.json";

    private const string CustomIdPrefix = "eigen-";
    private const string CustomIdPrefixV2 = "custom-";

    /// <summary>Instrument ids of format 1 and their ids in format 2.</summary>
    private static readonly Dictionary<string, string> InstrumentIds = new()
    {
        ["viool"] = "violin",
        ["altviool"] = "viola",
        ["cello"] = "cello",
        ["contrabas"] = "double-bass",
        ["piccolo"] = "piccolo",
        ["fluit"] = "flute",
        ["hobo"] = "oboe",
        ["engelse-hoorn"] = "cor-anglais",
        ["es-klarinet"] = "eb-clarinet",
        ["klarinet"] = "clarinet",
        ["altklarinet"] = "alto-clarinet",
        ["basklarinet"] = "bass-clarinet",
        ["fagot"] = "bassoon",
        ["contrafagot"] = "contrabassoon",
        ["sopraansaxofoon"] = "soprano-saxophone",
        ["altsaxofoon"] = "alto-saxophone",
        ["tenorsaxofoon"] = "tenor-saxophone",
        ["baritonsaxofoon"] = "baritone-saxophone",
        ["sopraancornet"] = "soprano-cornet",
        ["cornet"] = "cornet",
        ["trompet"] = "trumpet",
        ["bugel"] = "flugelhorn",
        ["althoorn"] = "tenor-horn",
        ["hoorn"] = "horn",
        ["bariton"] = "baritone",
        ["euphonium"] = "euphonium",
        ["trombone"] = "trombone",
        ["bastrombone"] = "bass-trombone",
        ["es-bas"] = "eb-bass",
        ["bes-bas"] = "bb-bass",
        ["tuba"] = "tuba",
        ["pauken"] = "timpani",
        ["slagwerk"] = "percussion",
        ["mallets"] = "mallets",
        ["drumstel"] = "drum-kit",
        ["piano"] = "piano",
        ["gitaar"] = "guitar",
        ["basgitaar"] = "bass-guitar",
        ["harp"] = "harp",
        ["zang"] = "vocals",
    };

    /// <summary>Group names of format 1 (in enum order, also for groups stored as a number) and in format 2.</summary>
    private static readonly (string V1, string V2)[] Groups =
    [
        ("Strijkers", "strings"),
        ("Houtblazers", "woodwinds"),
        ("Saxofoons", "saxophones"),
        ("Koper", "brass"),
        ("Slagwerk", "percussion"),
        ("Ritmesectie", "rhythmSection"),
        ("Overig", "other"),
    ];

    /// <summary>An object with at least one of the fields of a format 1 arrangement.</summary>
    public static bool LooksLikeArrangement(JsonObject obj)
        => obj.ContainsKey("naam") || obj.ContainsKey("musici") || obj.ContainsKey("stoelen") || obj.ContainsKey("eigenInstrumenten");

    /// <summary>Format 1 → format 2: an arrangement object, or the bare list of custom instruments.</summary>
    public static JsonNode ToVersion2(JsonNode node) => node switch
    {
        JsonArray instruments => new JsonObject
        {
            ["formatVersion"] = 2,
            ["instruments"] = Map(instruments, Instrument),
        },
        JsonObject arrangement => new JsonObject
        {
            ["formatVersion"] = 2,
            ["name"] = Copy(arrangement["naam"]) ?? "",
            ["musicians"] = Map(arrangement["musici"], m => Fields(m,
                ("id", Copy(m["id"])),
                ("name", Copy(m["naam"])),
                ("instrumentId", InstrumentId(m["instrumentId"])))),
            ["chairs"] = Map(arrangement["stoelen"], c => Fields(c,
                ("id", Copy(c["id"])),
                ("instrumentId", InstrumentId(c["instrumentId"])),
                ("part", Copy(c["partij"])),
                ("x", Copy(c["x"])),
                ("y", Copy(c["y"])),
                ("musicianId", Copy(c["musicusId"])))),
            ["customInstruments"] = Map(arrangement["eigenInstrumenten"], Instrument),
        },
        _ => throw new JsonException("Expected an arrangement or a list of instruments."),
    };

    private static JsonObject Instrument(JsonObject i) => Fields(i,
        ("id", InstrumentId(i["id"])),
        ("name", Copy(i["naam"])),
        ("abbreviation", Copy(i["afkorting"])),
        ("group", Group(i["groep"])),
        ("color", Copy(i["kleur"])));

    /// <summary>The format 2 id for an instrument id of format 1. Unknown ids stay as they are.</summary>
    private static JsonNode? InstrumentId(JsonNode? node)
    {
        if (node is not JsonValue value || !value.TryGetValue<string>(out var id))
        {
            return Copy(node);
        }
        if (InstrumentIds.TryGetValue(id, out var v2))
        {
            return v2;
        }
        return id.StartsWith(CustomIdPrefix, StringComparison.Ordinal) ? CustomIdPrefixV2 + id[CustomIdPrefix.Length..] : id;
    }

    /// <summary>The format 2 group; an unknown group becomes "other" rather than making the file unreadable.</summary>
    private static JsonNode? Group(JsonNode? node)
    {
        if (node is not JsonValue value)
        {
            return null;
        }
        if (value.TryGetValue<string>(out var name))
        {
            return Groups.FirstOrDefault(g => g.V1.Equals(name, StringComparison.OrdinalIgnoreCase)).V2 ?? "other";
        }
        return value.TryGetValue<int>(out var number) && number >= 0 && number < Groups.Length ? Groups[number].V2 : "other";
    }

    /// <summary>A list of objects converted one by one; missing means an empty list.</summary>
    private static JsonArray Map(JsonNode? node, Func<JsonObject, JsonObject> convert) => node switch
    {
        null => [],
        JsonArray array => new JsonArray(array.Select(item => (JsonNode?)convert(
            item as JsonObject ?? throw new JsonException("Expected an object in a list."))).ToArray()),
        _ => throw new JsonException("Expected a list."),
    };

    /// <summary>A new object with the given fields, leaving out the ones that were missing.</summary>
    private static JsonObject Fields(JsonObject source, params (string Name, JsonNode? Value)[] fields)
    {
        var result = new JsonObject();
        foreach (var (name, value) in fields.Where(f => f.Value is not null))
        {
            result[name] = value;
        }
        return result;
    }

    private static JsonNode? Copy(JsonNode? node) => node?.DeepClone();
}
