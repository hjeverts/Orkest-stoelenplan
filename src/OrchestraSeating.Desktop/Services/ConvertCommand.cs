using System.Runtime.InteropServices;
using OrchestraSeating.Shared.Storage;

namespace OrchestraSeating.Desktop.Services;

/// <summary>
/// <c>OrkestStoelenplan --convert</c>: converts files of an older version to the current file
/// format without opening the app, e.g. exports that were shared before version 1.3.
/// </summary>
internal static class ConvertCommand
{
    public const string Name = "--convert";

    private const string Usage = """
        Converts seating plan files of version 1.2 and earlier to the current file format.

        Usage: OrkestStoelenplan --convert [options] <file or folder>...

          <file or folder>   a .json file (saved arrangement, export or instrument list),
                             or a folder: all .json files in it and its subfolders

        Options:
          --output <folder>  put the converted files in this folder
          --in-place         replace the files themselves; the originals are kept as <file>.bak
          -h, --help         show this help

        Without options, "plan.json" is written to "plan-converted.json" and a folder
        "data" to "data-converted/". Files already in the current format are copied unchanged
        (or left alone with --in-place). The app converts its own saved data automatically.

        Exit code: 0 when all files are fine, 1 when a file could not be converted, 2 for
        wrong arguments.
        """;

    public static int Run(string[] args)
    {
        AttachToParentConsole();

        var paths = new List<string>();
        var inPlace = false;
        string? outputFolder = null;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "-h" or "--help":
                    Console.WriteLine(Usage);
                    return 0;
                case "--in-place":
                    inPlace = true;
                    break;
                case "--output" when i + 1 < args.Length:
                    outputFolder = Path.GetFullPath(args[++i]);
                    break;
                case "--output":
                    return UsageError("--output needs a folder.");
                case var option when option.StartsWith('-') && option.Length > 1:
                    return UsageError($"unknown option {option}.");
                default:
                    paths.Add(args[i]);
                    break;
            }
        }

        if (paths.Count == 0)
        {
            return UsageError("give at least one file or folder.");
        }
        if (inPlace && outputFolder is not null)
        {
            return UsageError("use either --in-place or --output, not both.");
        }

        var results = new List<ConversionResult>();
        foreach (var path in paths)
        {
            List<(string Input, string Output)> plan;
            try
            {
                plan = FileConverter.Plan(path, inPlace, outputFolder).ToList();
            }
            catch (FileNotFoundException ex)
            {
                Console.Error.WriteLine($"Error: {ex.Message}");
                results.Add(new ConversionResult(path, ConversionStatus.Failed, Message: ex.Message));
                continue;
            }

            if (plan.Count == 0)
            {
                Console.WriteLine($"No .json files in {path}");
            }
            foreach (var (input, output) in plan)
            {
                var result = FileConverter.ConvertAsync(input, output).GetAwaiter().GetResult();
                results.Add(result);
                Console.WriteLine(result.Status switch
                {
                    ConversionStatus.Converted => $"converted   {Relative(input)} -> {Relative(output)}",
                    ConversionStatus.AlreadyCurrent when result.Output is not null => $"up to date  {Relative(input)} -> {Relative(result.Output)} (copied)",
                    ConversionStatus.AlreadyCurrent => $"up to date  {Relative(input)}",
                    _ => $"FAILED      {Relative(input)}: {result.Message}",
                });
            }
        }

        var converted = results.Count(r => r.Status == ConversionStatus.Converted);
        var current = results.Count(r => r.Status == ConversionStatus.AlreadyCurrent);
        var failed = results.Count(r => r.Status == ConversionStatus.Failed);
        Console.WriteLine();
        Console.WriteLine($"{converted} converted, {current} already up to date, {failed} failed.");
        if (inPlace && converted > 0)
        {
            Console.WriteLine($"The original files are kept next to them with the extension {FileConverter.BackupExtension}.");
        }
        return failed > 0 ? 1 : 0;
    }

    private static int UsageError(string message)
    {
        Console.Error.WriteLine($"Error: {message}");
        Console.Error.WriteLine($"Run 'OrkestStoelenplan {Name} --help' for help.");
        return 2;
    }

    private static string Relative(string path)
    {
        var relative = Path.GetRelativePath(Environment.CurrentDirectory, path);
        return relative.StartsWith("..", StringComparison.Ordinal) ? path : relative;
    }

    /// <summary>
    /// On Windows the app is a GUI program without its own console; attach to the console of
    /// the command prompt it was started from, so the output is visible there. Output that is
    /// already redirected (to a file or a pipe) is left alone.
    /// </summary>
    private static void AttachToParentConsole()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var output = GetStdHandle(StandardOutputHandle);
        if ((output != IntPtr.Zero && output != new IntPtr(-1)) || !AttachConsole(AttachParentProcess))
        {
            return;
        }

        Console.SetOut(new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true });
        Console.SetError(new StreamWriter(Console.OpenStandardError()) { AutoFlush = true });
        // The prompt has already been printed; start on a fresh line.
        Console.WriteLine();
    }

    private const int AttachParentProcess = -1;
    private const int StandardOutputHandle = -11;

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetStdHandle(int handle);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AttachConsole(int processId);
}
