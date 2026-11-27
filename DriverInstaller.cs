using System.Diagnostics;

namespace KeyboardToggleWin;

/// <summary>Installs/uninstalls the Interception driver using the installer shipped next to the .exe.</summary>
public static class DriverInstaller
{
    private static string InstallerPath => Path.Combine(AppContext.BaseDirectory, "install-interception.exe");

    public static (bool ok, string output) Run(bool install)
    {
        if (!File.Exists(InstallerPath))
            return (false, $"{InstallerPath} not found");

        // The app already runs as administrator, so the installer inherits elevation.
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
        if (MessageBox.Show($"{what}\n\nWindows must be restarted for this to take effect. Restart now?",
                "KeyboardToggleWin", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 0") { CreateNoWindow = true, UseShellExecute = false });
        }
    }
}
