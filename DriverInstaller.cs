using System.Diagnostics;

namespace TecladoToggle;

/// <summary>Instala/desinstala el driver Interception con el instalador incluido junto al .exe.</summary>
public static class DriverInstaller
{
    private static string InstallerPath => Path.Combine(AppContext.BaseDirectory, "install-interception.exe");

    public static (bool ok, string output) Run(bool install)
    {
        if (!File.Exists(InstallerPath))
            return (false, $"No se encuentra {InstallerPath}");

        // La app ya se ejecuta como administrador, así que el instalador hereda los permisos.
        var psi = new ProcessStartInfo(InstallerPath, install ? "/install" : "/uninstall")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            WorkingDirectory = AppContext.BaseDirectory,
        };
        using var p = Process.Start(psi)!;
        var output = (p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd()).Trim();
        p.WaitForExit();
        var ok = p.ExitCode == 0 && !output.Contains("error", StringComparison.OrdinalIgnoreCase);
        return (ok, output);
    }

    public static void AskReboot(string what)
    {
        if (MessageBox.Show($"{what}\n\nHay que reiniciar Windows para que tenga efecto. ¿Reiniciar ahora?",
                "TecladoToggle", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 0") { CreateNoWindow = true, UseShellExecute = false });
        }
    }
}
