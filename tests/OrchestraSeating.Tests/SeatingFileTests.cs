using System.Text.Json.Nodes;
using OrchestraSeating.Shared.Models;
using OrchestraSeating.Shared.Storage;

namespace OrchestraSeating.Tests;

public class SeatingFileTests
{
    private static string Fixture(string relative)
        => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "format1", relative));

    [Fact]
    public void Reads_a_format1_arrangement()
    {
        var contents = SeatingFile.Read(Fixture("opstellingen/Harmonie Zoë.json"));

        Assert.Equal(SeatingFileKind.Arrangement, contents.Kind);
        Assert.Equal(1, contents.Version);
        Assert.True(contents.WasConverted);

        var arrangement = contents.Arrangement!;
        Assert.Equal("Harmonie Zoë", arrangement.Name);
        Assert.Equal(["Anna de Vries", "Zoë Bakker", "Piet Jansen"], arrangement.Musicians.Select(m => m.Name));
        Assert.Equal([StandardInstruments.Clarinet, StandardInstruments.Trumpet, "custom-0a1b2c3d4e5f"],
            arrangement.Musicians.Select(m => m.InstrumentId));

        // Seated musicians stay on their chair, with the instrument id converted.
        var anna = arrangement.Musicians[0];
        var chair = Assert.Single(arrangement.Chairs, c => c.MusicianId == anna.Id);
        Assert.Equal(StandardInstruments.Clarinet, chair.InstrumentId);
        Assert.Equal("1", chair.Part);
        Assert.Equal(3, arrangement.Chairs.Count(c => c.MusicianId is not null));

        var ukelele = Assert.Single(arrangement.CustomInstruments);
        Assert.Equal("custom-0a1b2c3d4e5f", ukelele.Id);
        Assert.Equal("Ukelele", ukelele.Name);
        Assert.Equal("Uke", ukelele.Abbreviation);
        Assert.Equal(InstrumentGroup.RhythmSection, ukelele.Group);
        Assert.Equal("#E0D4F7", ukelele.Color);
    }

    [Fact]
    public void Converts_every_standard_instrument_id_of_format1()
    {
        var arrangement = SeatingFile.ReadArrangement(Fixture("opstellingen/Alle instrumenten.json"));

        Assert.Equal(StandardInstruments.All.Count, arrangement.Chairs.Count);
        Assert.Equal(StandardInstruments.All.Select(i => i.Id), arrangement.Chairs.Select(c => c.InstrumentId));
    }

    [Fact]
    public void Reads_a_format1_instrument_list()
    {
        var contents = SeatingFile.Read(Fixture("instrumenten.json"));

        Assert.Equal(SeatingFileKind.Instruments, contents.Kind);
        Assert.Equal(1, contents.Version);
        Assert.Equal(["custom-0a1b2c3d4e5f", "custom-ffeeddccbbaa"], contents.Instruments!.Select(i => i.Id));
        Assert.Equal([InstrumentGroup.RhythmSection, InstrumentGroup.Woodwinds], contents.Instruments!.Select(i => i.Group));
    }

    [Fact]
    public void Writes_format2_in_english()
    {
        var arrangement = SeatingFile.ReadArrangement(Fixture("opstellingen/Harmonie Zoë.json"));

        var json = SeatingFile.Write(arrangement);
        var root = JsonNode.Parse(json)!.AsObject();

        Assert.Equal(["formatVersion", "name", "musicians", "chairs", "customInstruments"], root.Select(p => p.Key));
        Assert.Equal(2, (int)root["formatVersion"]!);
        Assert.Equal(["id", "name", "instrumentId"], root["musicians"]![0]!.AsObject().Select(p => p.Key));
        Assert.Equal(["id", "instrumentId", "part", "x", "y", "musicianId"], root["chairs"]![0]!.AsObject().Select(p => p.Key));
        Assert.Equal(["id", "name", "abbreviation", "group", "color"], root["customInstruments"]![0]!.AsObject().Select(p => p.Key));
        Assert.Equal("rhythmSection", (string)root["customInstruments"]![0]!["group"]!);
        Assert.Contains("\"Zoë Bakker\"", json);
    }

    [Fact]
    public void Format2_round_trips_unchanged()
    {
        var arrangement = SeatingFile.ReadArrangement(Fixture("opstellingen/Harmonie Zoë.json"));
        var json = SeatingFile.Write(arrangement);

        var contents = SeatingFile.Read(json);

        Assert.Equal(2, contents.Version);
        Assert.False(contents.WasConverted);
        Assert.Equal(json, SeatingFile.Write(contents));
    }

    [Fact]
    public void Instrument_list_round_trips_as_format2()
    {
        var instruments = SeatingFile.ReadInstruments(Fixture("instrumenten.json"));
        var json = SeatingFile.Write(instruments);

        var contents = SeatingFile.Read(json);

        Assert.Equal(SeatingFileKind.Instruments, contents.Kind);
        Assert.Equal(2, contents.Version);
        Assert.Equal(json, SeatingFile.Write(contents));
    }

    [Fact]
    public void Newer_format_is_refused_as_too_new()
    {
        var ex = Assert.Throws<SeatingFileException>(() => SeatingFile.Read("""{ "formatVersion": 3, "name": "x" }"""));
        Assert.Equal(SeatingFileError.TooNew, ex.Error);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{ "something": "else" }""")]
    [InlineData("""{ "formatVersion": "two" }""")]
    [InlineData("42")]
    [InlineData("""{ "naam": 5 }""")]
    public void Other_content_is_invalid(string json)
    {
        var ex = Assert.Throws<SeatingFileException>(() => SeatingFile.Read(json));
        Assert.Equal(SeatingFileError.Invalid, ex.Error);
    }

    [Fact]
    public void Unknown_group_and_unknown_instrument_survive_format1()
    {
        var arrangement = SeatingFile.ReadArrangement("""
            {
              "naam": "Test",
              "stoelen": [ { "instrumentId": "theremin", "x": 1, "y": 2 } ],
              "eigenInstrumenten": [ { "id": "eigen-abc", "naam": "X", "groep": "Onbekend" } ]
            }
            """);

        Assert.Equal("theremin", Assert.Single(arrangement.Chairs).InstrumentId);
        Assert.Equal(InstrumentGroup.Other, Assert.Single(arrangement.CustomInstruments).Group);
        Assert.Equal("custom-abc", arrangement.CustomInstruments[0].Id);
    }
}
