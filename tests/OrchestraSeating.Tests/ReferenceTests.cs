using System.Runtime.CompilerServices;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using OrchestraSeating.Shared.Models;
using OrchestraSeating.Shared.Storage;

namespace OrchestraSeating.Tests;

/// <summary>
/// The files in <c>tests/fixtures/reference/</c> hold results of this app that the Python version
/// has to reproduce (see <c>tests/test_reference.py</c>). These tests check that they are still
/// what this app gives. With ORKEST_REFERENCE=write the results are written instead, for the
/// inputs already in the files.
/// </summary>
public class ReferenceTests
{
    private static readonly JsonSerializerOptions Compact = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    [Fact]
    public void Standard_arrangements() => Check("standard-arrangements.json", _ =>
        Enum.GetValues<OrchestraType>().Select(type => new JsonObject
        {
            ["orchestra"] = type.ToString(),
            ["chairs"] = new JsonArray(StandardArrangements.Create(type)
                .Select(c => (JsonNode)new JsonArray(c.InstrumentId, c.Part, c.X, c.Y)).ToArray()),
        }));

    [Fact]
    public void Aligning_and_placing_chairs() => Check("layout.json", cases => cases.Select(input =>
    {
        var chairs = input["chairs"]!.AsArray().Select(p => ((double)p![0]!, (double)p[1]!)).ToList();
        var neighbours = input["neighbours"]!.AsArray().Select(i => (int)i!).ToList();
        var placement = ChairPlacement.Find(chairs, neighbours);
        return new JsonObject
        {
            ["name"] = input["name"]!.DeepClone(),
            ["chairs"] = Points(chairs),
            ["neighbours"] = input["neighbours"]!.DeepClone(),
            ["aligned"] = Points(ChairAlignment.Align(chairs)),
            ["newChair"] = Point(placement.NewChair),
            ["chairsAfterPlacing"] = Points(placement.Chairs),
            ["shiftedCount"] = placement.ShiftedCount,
        };
    }));

    [Fact]
    public void Reading_and_converting_files() => Check("conversion.json", cases => cases.Select(input =>
    {
        var result = new JsonObject
        {
            ["name"] = input["name"]!.DeepClone(),
            ["file"] = input["file"]!.DeepClone(),
        };
        try
        {
            result["written"] = JsonNode.Parse(SeatingFile.Write(SeatingFile.Read((string)input["file"]!)));
        }
        catch (SeatingFileException ex)
        {
            result["error"] = ex.Error.ToString();
        }
        return result;
    }));

    private static JsonArray Points(IEnumerable<(double X, double Y)> points) => new(points.Select(p => (JsonNode)Point(p)).ToArray());

    private static JsonArray Point((double X, double Y) p) => new(p.X, p.Y);

    private static void Check(string file, Func<List<JsonObject>, IEnumerable<JsonObject>> calculate, [CallerFilePath] string source = "")
    {
        var path = Path.Combine(Path.GetDirectoryName(source)!, "..", "fixtures", "reference", file);
        var stored = File.Exists(path)
            ? JsonNode.Parse(File.ReadAllText(path))!.AsArray().Select(n => n!.AsObject()).ToList()
            : [];
        // One case per line, so a difference is easy to find.
        var lines = calculate(stored).Select(c => c.ToJsonString(Compact)).ToList();
        if (Environment.GetEnvironmentVariable("ORKEST_REFERENCE") == "write")
        {
            File.WriteAllText(path, "[\n" + string.Join(",\n", lines) + "\n]\n");
            return;
        }

        Assert.Equal(stored.Select(c => c.ToJsonString(Compact)), lines);
    }
}
