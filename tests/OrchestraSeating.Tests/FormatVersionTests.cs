using OrchestraSeating.Shared.Storage;

namespace OrchestraSeating.Tests;

/// <summary>
/// Files of every format version ever written must stay readable. Fixtures/format&lt;n&gt;/
/// holds files as version n wrote them; when the format changes, add a folder for the new
/// version (and keep the old ones).
/// </summary>
public class FormatVersionTests
{
    private static string Fixtures => Path.Combine(AppContext.BaseDirectory, "Fixtures");

    public static TheoryData<int> AllVersions()
    {
        var data = new TheoryData<int>();
        for (var version = 1; version <= SeatingFile.CurrentVersion; version++)
        {
            data.Add(version);
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(AllVersions))]
    public void There_are_fixture_files_for_every_format_version(int version)
    {
        var folder = Path.Combine(Fixtures, $"format{version}");
        Assert.True(Directory.Exists(folder), $"Add files written in format {version} to {folder}.");
        Assert.NotEmpty(Directory.EnumerateFiles(folder, "*.json", SearchOption.AllDirectories));
    }

    [Theory]
    [MemberData(nameof(AllVersions))]
    public void Every_fixture_file_reads_with_its_own_version(int version)
    {
        foreach (var file in Directory.EnumerateFiles(Path.Combine(Fixtures, $"format{version}"), "*.json", SearchOption.AllDirectories))
        {
            var contents = SeatingFile.Read(File.ReadAllText(file));
            Assert.Equal(version, contents.Version);
            Assert.Equal(version < SeatingFile.CurrentVersion, contents.WasConverted);
        }
    }

    [Fact]
    public void Format1_converts_to_exactly_the_format2_fixtures()
    {
        var pairs = new[]
        {
            ("format1/opstellingen/Harmonie Zoë.json", "format2/arrangements/Harmonie Zoë.json"),
            ("format1/opstellingen/Alle instrumenten.json", "format2/arrangements/Alle instrumenten.json"),
            ("format1/instrumenten.json", "format2/instruments.json"),
        };
        foreach (var (v1, v2) in pairs)
        {
            var converted = SeatingFile.Write(SeatingFile.Read(File.ReadAllText(Path.Combine(Fixtures, v1))));
            Assert.Equal(File.ReadAllText(Path.Combine(Fixtures, v2)), converted);
        }
    }

    [Fact]
    public void Files_of_the_current_version_are_written_unchanged()
    {
        foreach (var file in Directory.EnumerateFiles(Path.Combine(Fixtures, $"format{SeatingFile.CurrentVersion}"), "*.json", SearchOption.AllDirectories))
        {
            var json = File.ReadAllText(file);
            Assert.Equal(json, SeatingFile.Write(SeatingFile.Read(json)));
        }
    }
}
