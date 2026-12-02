using OrchestraSeating.Shared.Models;

namespace OrchestraSeating.Shared.Storage;

/// <summary>What <see cref="DataFolderMigration.MigrateAsync"/> did.</summary>
/// <param name="BackupFolder">Where the original files were copied to; <c>null</c> if there was nothing to convert.</param>
/// <param name="Converted">Number of arrangements converted.</param>
/// <param name="Failed">File names of arrangements that could not be read; they are only in the backup now.</param>
public sealed record MigrationReport(string? BackupFolder, int Converted, IReadOnlyList<string> Failed)
{
    public static readonly MigrationReport Nothing = new(null, 0, []);

    public bool Migrated => BackupFolder is not null;
}

/// <summary>
/// Converts the data folder of version 1.2 and earlier (<c>opstellingen/</c> and
/// <c>instrumenten.json</c>, file format 1) to the current layout and format. First all
/// original files are copied to <c>backup-1.2/</c>; only then are they converted and removed.
/// If the conversion is interrupted, the originals are still there and the next start tries
/// again (with a fresh backup).
/// </summary>
public static class DataFolderMigration
{
    public const string BackupFolderName = "backup-1.2";

    public static async Task<MigrationReport> MigrateAsync(string baseFolder, CancellationToken cancellationToken = default)
    {
        var oldArrangements = Path.Combine(baseFolder, FormatV1.ArrangementsFolder);
        var oldInstruments = Path.Combine(baseFolder, FormatV1.InstrumentsFile);
        if (!Directory.Exists(oldArrangements) && !File.Exists(oldInstruments))
        {
            return MigrationReport.Nothing;
        }

        // 1. Backup of everything, before anything changes.
        var backup = FreeFolder(Path.Combine(baseFolder, BackupFolderName));
        Directory.CreateDirectory(backup);
        if (Directory.Exists(oldArrangements))
        {
            CopyFolder(oldArrangements, Path.Combine(backup, FormatV1.ArrangementsFolder));
        }
        if (File.Exists(oldInstruments))
        {
            File.Copy(oldInstruments, Path.Combine(backup, FormatV1.InstrumentsFile));
        }

        var converted = 0;
        var failed = new List<string>();

        // 2. Custom instruments, merged with any that are already in the new file.
        var newInstruments = Path.Combine(baseFolder, JsonFileStore.InstrumentsFileName);
        if (File.Exists(oldInstruments))
        {
            try
            {
                var instruments = SeatingFile.ReadInstruments(await File.ReadAllTextAsync(oldInstruments, cancellationToken));
                if (File.Exists(newInstruments))
                {
                    var existing = SeatingFile.ReadInstruments(await File.ReadAllTextAsync(newInstruments, cancellationToken));
                    instruments = existing.Concat(instruments.Where(i => existing.All(e => e.Id != i.Id))).ToList();
                }
                await JsonFileStore.WriteAsync(newInstruments, SeatingFile.Write(instruments), cancellationToken);
            }
            catch (SeatingFileException)
            {
                failed.Add(FormatV1.InstrumentsFile);
            }
        }

        // 3. Arrangements, keeping their file names (the name in the list comes from the file name).
        if (Directory.Exists(oldArrangements))
        {
            var newArrangements = Path.Combine(baseFolder, JsonFileStore.ArrangementsFolderName);
            foreach (var file in Directory.EnumerateFiles(oldArrangements, "*.json").Order(StringComparer.Ordinal))
            {
                Arrangement arrangement;
                try
                {
                    arrangement = SeatingFile.ReadArrangement(await File.ReadAllTextAsync(file, cancellationToken));
                }
                catch (SeatingFileException)
                {
                    failed.Add(Path.GetFileName(file));
                    continue;
                }

                await JsonFileStore.WriteAsync(Path.Combine(newArrangements, Path.GetFileName(file)),
                    SeatingFile.Write(arrangement), cancellationToken);
                converted++;
            }
        }

        // 4. Only now remove the originals; they are in the backup.
        if (Directory.Exists(oldArrangements))
        {
            Directory.Delete(oldArrangements, recursive: true);
        }
        File.Delete(oldInstruments);

        return new MigrationReport(backup, converted, failed);
    }

    /// <summary><paramref name="folder"/> itself if it does not exist yet, otherwise "folder-2", "folder-3", …</summary>
    private static string FreeFolder(string folder)
    {
        var candidate = folder;
        for (var number = 2; Directory.Exists(candidate) || File.Exists(candidate); number++)
        {
            candidate = $"{folder}-{number}";
        }
        return candidate;
    }

    private static void CopyFolder(string source, string target)
    {
        Directory.CreateDirectory(target);
        foreach (var file in Directory.EnumerateFiles(source))
        {
            File.Copy(file, Path.Combine(target, Path.GetFileName(file)));
        }
        foreach (var folder in Directory.EnumerateDirectories(source))
        {
            CopyFolder(folder, Path.Combine(target, Path.GetFileName(folder)));
        }
    }
}
