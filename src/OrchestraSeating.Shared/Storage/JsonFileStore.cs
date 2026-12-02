using System.Text.Json;
using OrchestraSeating.Shared.Models;

namespace OrchestraSeating.Shared.Storage;

/// <summary>
/// Stores every arrangement as <c>opstellingen/&lt;name&gt;.json</c> and the custom instruments
/// in <c>instrumenten.json</c>, both under <paramref name="baseFolder"/>.
/// </summary>
public sealed class JsonFileStore(string baseFolder) : IArrangementStore
{
    // Folder and file names of file format 1; they become English with format 2.
    private readonly string _arrangementsFolder = Path.Combine(baseFolder, "opstellingen");
    private readonly string _instrumentsPath = Path.Combine(baseFolder, "instrumenten.json");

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

    public Task<Arrangement?> LoadAsync(string name, CancellationToken cancellationToken = default)
        => ReadAsync<Arrangement>(PathFor(name), cancellationToken);

    public Task SaveAsync(Arrangement arrangement, CancellationToken cancellationToken = default)
        => WriteAsync(PathFor(arrangement.Name), arrangement, cancellationToken);

    public async Task<IReadOnlyList<Instrument>> GetCustomInstrumentsAsync(CancellationToken cancellationToken = default)
        => await ReadAsync<List<Instrument>>(_instrumentsPath, cancellationToken) ?? [];

    public Task SaveCustomInstrumentsAsync(IReadOnlyList<Instrument> instruments, CancellationToken cancellationToken = default)
        => WriteAsync(_instrumentsPath, instruments, cancellationToken);

    private static async Task<T?> ReadAsync<T>(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return default;
        }

        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<T>(stream, ArrangementJson.Options, cancellationToken);
    }

    private static async Task WriteAsync<T>(string path, T value, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        // Write to a temporary file first, so a crash halfway does not leave half a file behind.
        var temporary = path + ".tmp";
        await using (var stream = File.Create(temporary))
        {
            await JsonSerializer.SerializeAsync(stream, value, ArrangementJson.Options, cancellationToken);
        }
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
            // User-facing message; it moves to the translation files in a later step.
            throw new ArgumentException($"Ongeldige naam voor een opstelling: \"{name}\".");
        }

        return Path.Combine(_arrangementsFolder, name + ".json");
    }
}
