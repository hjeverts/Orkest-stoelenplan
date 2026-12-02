using OrchestraSeating.Shared.Models;
using OrchestraSeating.Shared.Storage;

namespace OrchestraSeating.Tests;

public class DataFolderMigrationTests
{
    [Fact]
    public async Task Converts_a_format1_data_folder_after_making_a_backup()
    {
        using var folder = new TempFolder().WithFormat1Data();
        var originalArrangement = await File.ReadAllTextAsync(folder["opstellingen/Harmonie Zoë.json"]);
        var originalInstruments = await File.ReadAllTextAsync(folder["instrumenten.json"]);
        var store = new JsonFileStore(folder.Path);

        var report = await store.MigrateAsync();

        Assert.True(report.Migrated);
        Assert.Equal(2, report.Converted);
        Assert.Empty(report.Failed);
        Assert.Equal(folder["backup-1.2"], report.BackupFolder);

        // Backup holds the untouched originals; the old layout is gone.
        Assert.Equal(originalArrangement, await File.ReadAllTextAsync(folder["backup-1.2/opstellingen/Harmonie Zoë.json"]));
        Assert.Equal(originalInstruments, await File.ReadAllTextAsync(folder["backup-1.2/instrumenten.json"]));
        Assert.False(Directory.Exists(folder["opstellingen"]));
        Assert.False(File.Exists(folder["instrumenten.json"]));

        // The store finds everything in the new layout.
        Assert.Equal(["Alle instrumenten", "Harmonie Zoë"], await store.GetNamesAsync());
        var arrangement = await store.LoadAsync("Harmonie Zoë");
        Assert.Equal(3, arrangement!.Musicians.Count);
        Assert.Contains("\"formatVersion\": 2", await File.ReadAllTextAsync(folder["arrangements/Harmonie Zoë.json"]));
        Assert.Equal(["custom-0a1b2c3d4e5f", "custom-ffeeddccbbaa"], (await store.GetCustomInstrumentsAsync()).Select(i => i.Id));
    }

    [Fact]
    public async Task Second_start_does_nothing()
    {
        using var folder = new TempFolder().WithFormat1Data();
        await DataFolderMigration.MigrateAsync(folder.Path);

        var report = await DataFolderMigration.MigrateAsync(folder.Path);

        Assert.False(report.Migrated);
        Assert.False(Directory.Exists(folder["backup-1.2-2"]));
    }

    [Fact]
    public async Task Empty_or_new_folder_needs_nothing()
    {
        using var folder = new TempFolder();
        Assert.False((await DataFolderMigration.MigrateAsync(folder.Path)).Migrated);
        Assert.False((await DataFolderMigration.MigrateAsync(folder["does-not-exist"])).Migrated);
    }

    [Fact]
    public async Task Unreadable_files_are_reported_and_kept_in_the_backup()
    {
        using var folder = new TempFolder().WithFormat1Data();
        await File.WriteAllTextAsync(folder["opstellingen/Kapot.json"], "{ dit is geen json");

        var report = await DataFolderMigration.MigrateAsync(folder.Path);

        Assert.Equal(2, report.Converted);
        Assert.Equal(["Kapot.json"], report.Failed);
        Assert.True(File.Exists(folder["backup-1.2/opstellingen/Kapot.json"]));
        Assert.False(File.Exists(folder["arrangements/Kapot.json"]));
    }

    [Fact]
    public async Task Existing_backup_is_never_overwritten()
    {
        using var folder = new TempFolder().WithFormat1Data();
        Directory.CreateDirectory(folder["backup-1.2"]);
        await File.WriteAllTextAsync(folder["backup-1.2/keep.txt"], "earlier backup");

        var report = await DataFolderMigration.MigrateAsync(folder.Path);

        Assert.Equal(folder["backup-1.2-2"], report.BackupFolder);
        Assert.Equal("earlier backup", await File.ReadAllTextAsync(folder["backup-1.2/keep.txt"]));
    }

    [Fact]
    public async Task Merges_old_custom_instruments_with_new_ones()
    {
        using var folder = new TempFolder().WithFormat1Data();
        var store = new JsonFileStore(folder.Path);
        var flute = new Instrument { Id = "custom-new", Name = "Blokfluit", Group = InstrumentGroup.Woodwinds };
        await store.SaveCustomInstrumentsAsync([flute]);

        await store.MigrateAsync();

        Assert.Equal(["custom-new", "custom-0a1b2c3d4e5f", "custom-ffeeddccbbaa"],
            (await store.GetCustomInstrumentsAsync()).Select(i => i.Id));
    }

    [Fact]
    public async Task Store_reads_a_format1_file_that_ends_up_in_the_new_folder()
    {
        using var folder = new TempFolder().WithFormat1Data();
        Directory.CreateDirectory(folder["arrangements"]);
        File.Copy(folder["opstellingen/Harmonie Zoë.json"], folder["arrangements/Oud.json"]);

        var arrangement = await new JsonFileStore(folder.Path).LoadAsync("Oud");

        Assert.Equal(StandardInstruments.Clarinet, arrangement!.Musicians[0].InstrumentId);
    }

    [Fact]
    public async Task Invalid_names_are_refused()
    {
        using var folder = new TempFolder();
        var store = new JsonFileStore(folder.Path);

        var ex = await Assert.ThrowsAsync<InvalidArrangementNameException>(() => store.SaveAsync(new Arrangement { Name = "../buiten" }));
        Assert.Equal("../buiten", ex.Name);
    }
}
