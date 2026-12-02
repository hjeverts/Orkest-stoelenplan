using OrchestraSeating.Shared.Storage;

namespace OrchestraSeating.Tests;

public class FileConverterTests
{
    [Fact]
    public async Task Converts_a_folder_into_a_converted_copy()
    {
        using var folder = new TempFolder().WithFormat1Data();
        var original = await File.ReadAllTextAsync(folder["opstellingen/Harmonie Zoë.json"]);

        var plan = FileConverter.Plan(folder.Path, inPlace: false, outputFolder: null).ToList();
        var results = new List<ConversionResult>();
        foreach (var (input, output) in plan)
        {
            results.Add(await FileConverter.ConvertAsync(input, output));
        }

        Assert.Equal(3, results.Count);
        Assert.All(results, r => Assert.Equal(ConversionStatus.Converted, r.Status));
        var converted = folder.Path + "-converted";
        try
        {
            Assert.Equal(2, SeatingFile.Read(await File.ReadAllTextAsync(Path.Combine(converted, "opstellingen", "Harmonie Zoë.json"))).Version);
            Assert.Equal(2, SeatingFile.Read(await File.ReadAllTextAsync(Path.Combine(converted, "instrumenten.json"))).Version);
            // The originals are untouched.
            Assert.Equal(original, await File.ReadAllTextAsync(folder["opstellingen/Harmonie Zoë.json"]));
        }
        finally
        {
            Directory.Delete(converted, recursive: true);
        }
    }

    [Fact]
    public async Task Converts_a_file_in_place_keeping_a_backup()
    {
        using var folder = new TempFolder().WithFormat1Data();
        var file = folder["opstellingen/Harmonie Zoë.json"];
        var original = await File.ReadAllTextAsync(file);

        var (input, output) = Assert.Single(FileConverter.Plan(file, inPlace: true, outputFolder: null));
        var result = await FileConverter.ConvertAsync(input, output);

        Assert.Equal(ConversionStatus.Converted, result.Status);
        Assert.Equal(file, result.Output);
        Assert.Equal(original, await File.ReadAllTextAsync(file + ".bak"));
        Assert.Equal(2, SeatingFile.Read(await File.ReadAllTextAsync(file)).Version);
    }

    [Fact]
    public void Single_file_goes_next_to_the_original_or_into_the_output_folder()
    {
        using var folder = new TempFolder().WithFormat1Data();
        var file = folder["instrumenten.json"];

        Assert.Equal(folder["instrumenten-converted.json"], Assert.Single(FileConverter.Plan(file, false, null)).Output);
        Assert.Equal(folder["out/instrumenten.json"], Assert.Single(FileConverter.Plan(file, false, folder["out"])).Output);
    }

    [Fact]
    public async Task Current_files_are_skipped_in_place_and_copied_otherwise()
    {
        using var folder = new TempFolder();
        var file = folder["nieuw.json"];
        var json = SeatingFile.Write(new Shared.Models.Arrangement { Name = "Nieuw" });
        await File.WriteAllTextAsync(file, json);

        var inPlace = await FileConverter.ConvertAsync(file, file);
        var copied = await FileConverter.ConvertAsync(file, folder["out/nieuw.json"]);

        Assert.Equal(ConversionStatus.AlreadyCurrent, inPlace.Status);
        Assert.False(File.Exists(file + ".bak"));
        Assert.Equal(ConversionStatus.AlreadyCurrent, copied.Status);
        Assert.Equal(json, await File.ReadAllTextAsync(folder["out/nieuw.json"]));
    }

    [Fact]
    public async Task Broken_files_fail_without_writing_anything()
    {
        using var folder = new TempFolder();
        var file = folder["kapot.json"];
        await File.WriteAllTextAsync(file, "{");

        var result = await FileConverter.ConvertAsync(file, file);

        Assert.Equal(ConversionStatus.Failed, result.Status);
        Assert.NotNull(result.Message);
        Assert.False(File.Exists(file + ".bak"));
        Assert.Equal("{", await File.ReadAllTextAsync(file));
    }

    [Fact]
    public void Missing_path_is_reported()
    {
        Assert.Throws<FileNotFoundException>(() => FileConverter.Plan("/does/not/exist", false, null).ToList());
    }
}
