namespace OrchestraSeating.Shared.Storage;

public enum ConversionStatus
{
    /// <summary>Converted to the current format.</summary>
    Converted,

    /// <summary>Already in the current format; copied unchanged, or left alone when converting in place.</summary>
    AlreadyCurrent,

    /// <summary>Could not be read (see the message).</summary>
    Failed,
}

/// <param name="Output">The file written, if any.</param>
public sealed record ConversionResult(string Input, ConversionStatus Status, string? Output = null, string? Message = null);

/// <summary>
/// Converts seating plan files of an older version (saved arrangements, exports and the
/// custom instruments list) to the current file format. Used by the <c>--convert</c> command.
/// </summary>
public static class FileConverter
{
    public const string BackupExtension = ".bak";
    public const string ConvertedSuffix = "-converted";

    /// <summary>
    /// The files to convert for one argument: the file itself, or all <c>*.json</c> files in a
    /// folder and its subfolders. With <paramref name="inPlace"/> false, a file "plan.json"
    /// goes to "plan-converted.json" and a folder "data" to "data-converted/"; with
    /// <paramref name="outputFolder"/> everything goes into that folder instead.
    /// </summary>
    public static IEnumerable<(string Input, string Output)> Plan(string path, bool inPlace, string? outputFolder)
    {
        path = Path.GetFullPath(path);
        if (File.Exists(path))
        {
            var output = inPlace ? path
                : outputFolder is not null ? Path.Combine(outputFolder, Path.GetFileName(path))
                : Path.Combine(Path.GetDirectoryName(path)!, Path.GetFileNameWithoutExtension(path) + ConvertedSuffix + Path.GetExtension(path));
            yield return (path, output);
            yield break;
        }

        if (!Directory.Exists(path))
        {
            throw new FileNotFoundException($"'{path}' does not exist.", path);
        }

        var folder = path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var target = inPlace ? folder
            : outputFolder is not null ? Path.Combine(outputFolder, Path.GetFileName(folder))
            : folder + ConvertedSuffix;
        foreach (var file in Directory.EnumerateFiles(folder, "*.json", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            yield return (file, Path.Combine(target, Path.GetRelativePath(folder, file)));
        }
    }

    /// <summary>
    /// Converts one file. If <paramref name="output"/> is the input itself, the original is
    /// kept next to it as "&lt;file&gt;.bak".
    /// </summary>
    public static async Task<ConversionResult> ConvertAsync(string input, string output, CancellationToken cancellationToken = default)
    {
        SeatingFileContents contents;
        try
        {
            contents = SeatingFile.Read(await File.ReadAllTextAsync(input, cancellationToken));
        }
        catch (SeatingFileException ex)
        {
            return new ConversionResult(input, ConversionStatus.Failed, Message: ex.Message);
        }
        catch (IOException ex)
        {
            return new ConversionResult(input, ConversionStatus.Failed, Message: ex.Message);
        }

        var inPlace = string.Equals(Path.GetFullPath(input), Path.GetFullPath(output), StringComparison.Ordinal);
        if (!contents.WasConverted)
        {
            // Copied unchanged, so a converted folder is complete.
            if (inPlace)
            {
                return new ConversionResult(input, ConversionStatus.AlreadyCurrent);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            File.Copy(input, output, overwrite: true);
            return new ConversionResult(input, ConversionStatus.AlreadyCurrent, output);
        }

        if (inPlace)
        {
            File.Copy(input, input + BackupExtension, overwrite: true);
        }
        await JsonFileStore.WriteAsync(output, SeatingFile.Write(contents), cancellationToken);
        return new ConversionResult(input, ConversionStatus.Converted, output);
    }
}
