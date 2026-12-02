using System.Text.Json;
using System.Text.Json.Serialization;

namespace OrchestraSeating.Desktop.Services;

/// <summary>Personal settings of this computer, in <c>settings.json</c> in the data folder.</summary>
public sealed class AppSettings
{
    public const string FileName = "settings.json";

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    /// <summary>The chosen language ("en", "nl", …); <c>null</c> until the user picks one, so the system language is used.</summary>
    [JsonPropertyName("language")]
    public string? Language { get; set; }

    /// <summary>Reads the settings; missing or unreadable settings give the defaults.</summary>
    public static AppSettings Load(string path)
    {
        try
        {
            return File.Exists(path)
                ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), Options) ?? new AppSettings()
                : new AppSettings();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new AppSettings();
        }
    }

    /// <summary>Saves the settings; a failure is not worth bothering the user about, so it is ignored.</summary>
    public void Save(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(this, Options));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}
