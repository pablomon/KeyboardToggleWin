using System.Text.Json;

namespace TecladoToggle;

public class Settings
{
    /// <summary>Hardware ID (según Interception) del teclado interno.</summary>
    public string? HardwareId { get; set; }

    /// <summary>Bloquear el teclado interno nada más arrancar la app.</summary>
    public bool BlockOnStart { get; set; }

    private static string PathFile => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "TecladoToggle", "settings.json");

    public static Settings Load()
    {
        try
        {
            if (File.Exists(PathFile))
                return JsonSerializer.Deserialize<Settings>(File.ReadAllText(PathFile)) ?? new();
        }
        catch { /* ajustes corruptos: empezar de cero */ }
        return new();
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathFile)!);
        File.WriteAllText(PathFile, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }
}
