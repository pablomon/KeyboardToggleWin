using System.Text.Json;

namespace KeyboardToggleWin;

public class Settings
{
    /// <summary>Hardware ID (as reported by Interception) of the internal keyboard.</summary>
    public string? HardwareId { get; set; }

    /// <summary>Block the internal keyboard as soon as the app starts.</summary>
    public bool BlockOnStart { get; set; }

    private static string PathFile => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "KeyboardToggleWin", "settings.json");

    public static Settings Load()
    {
        try
        {
            if (File.Exists(PathFile))
                return JsonSerializer.Deserialize<Settings>(File.ReadAllText(PathFile)) ?? new();
        }
        catch { /* corrupt settings: start fresh */ }
        return new();
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathFile)!);
        File.WriteAllText(PathFile, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }
}
