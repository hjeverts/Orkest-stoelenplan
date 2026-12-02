using OrchestraSeating.Shared.Models;

namespace OrchestraSeating.Shared.Storage;

/// <summary>
/// Stores every arrangement as <c>arrangements/&lt;name&gt;.json</c> and the custom instruments
/// in <c>instruments.json</c>, both under <paramref name="baseFolder"/>. Data of an older
/// version is converted by <see cref="MigrateAsync"/>; files in an older format that end up in
/// the folder anyway are converted while reading.
/// </summary>
public sealed class JsonFileStore(string baseFolder) : IArrangementStore
{
    public const string ArrangementsFolderName = "arrangements";
    public const string InstrumentsFileName = "instruments.json";

    private readonly string _arrangementsFolder = Path.Combine(baseFolder, ArrangementsFolderName);
    private readonly string _instrumentsPath = Path.Combine(baseFolder, InstrumentsFileName);

    public string BaseFolder => baseFolder;

    /// <summary>Converts data of version 1.2 and earlier in this folder; see <see cref="DataFolderMigration"/>.</summary>
    public Task<MigrationReport> MigrateAsync(CancellationToken cancellationToken = default)
        => DataFolderMigration.MigrateAsync(baseFolder, cancellationToken);

    public Task<IReadOnlyList<string>> GetNamesAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<string> names = Directory.Exists(_arrangementsFolder)
            ? Directory.EnumerateFiles(_arrangementsFolder, "*.json")
                .Select(Path.GetFileNameWithoutExtension)
                .OfType<string>()
                .Order(StringComparer.CurrentCultureIgnoreCase)
                .ToList()
            : [];
        return Task.FromResult(names);
    }

    public async Task<Arrangement?> LoadAsync(string name, CancellationToken cancellationToken = default)
    {
        var path = PathFor(name);
        return File.Exists(path)
            ? SeatingFile.ReadArrangement(await File.ReadAllTextAsync(path, cancellationToken))
            : null;
    }

    public Task SaveAsync(Arrangement arrangement, CancellationToken cancellationToken = default)
        => WriteAsync(PathFor(arrangement.Name), SeatingFile.Write(arrangement), cancellationToken);

    public async Task<IReadOnlyList<Instrument>> GetCustomInstrumentsAsync(CancellationToken cancellationToken = default)
        => File.Exists(_instrumentsPath)
            ? SeatingFile.ReadInstruments(await File.ReadAllTextAsync(_instrumentsPath, cancellationToken))
            : [];

    public Task SaveCustomInstrumentsAsync(IReadOnlyList<Instrument> instruments, CancellationToken cancellationToken = default)
        => WriteAsync(_instrumentsPath, SeatingFile.Write(instruments), cancellationToken);

    /// <summary>Writes to a temporary file first, so a crash halfway does not leave half a file behind.</summary>
    internal static async Task WriteAsync(string path, string contents, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + ".tmp";
        await File.WriteAllTextAsync(temporary, contents, cancellationToken);
        File.Move(temporary, path, overwrite: true);
    }

    /// <summary>
    /// Turns an arrangement name into a file path. Names also come from outside through the
    /// API, so anything that could point outside the folder is refused.
    /// </summary>
    private string PathFor(string name)
    {
        name = name.Trim();
        if (name.Length == 0
            || name.StartsWith('.')
            || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            || name.Contains('/')
            || name.Contains('\\'))
        {
            throw new InvalidArrangementNameException(name);
        }

        return Path.Combine(_arrangementsFolder, name + ".json");
    }
}

/// <summary>An arrangement name that cannot be used as a file name.</summary>
public sealed class InvalidArrangementNameException(string name)
    : ArgumentException($"Invalid name for an arrangement: \"{name}\".")
{
    public string Name { get; } = name;
}
