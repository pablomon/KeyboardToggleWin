namespace KeyboardToggleWin;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Single instance
        using var mutex = new Mutex(true, "KeyboardToggleWin_SingleInstance", out var first);
        if (!first) return;

        ApplicationConfiguration.Initialize();

        var blocker = KeyboardBlocker.TryStart(Settings.Load().HardwareId, out var error, out var driverMissing);
        if (blocker is null)
        {
            if (driverMissing)
            {
                var answer = MessageBox.Show(
                    "Blocking the keyboard instantly requires the Interception driver (installed only once).\n\n" +
                    "Install it now?\n\n(If you already installed it, you just need to restart Windows.)",
                    "KeyboardToggleWin", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (answer == DialogResult.Yes)
                {
                    var (ok, output) = DriverInstaller.Run(install: true);
                    if (ok)
                        DriverInstaller.AskReboot("Driver installed. After restarting, open KeyboardToggleWin again.");
                    else
                        MessageBox.Show($"Could not install the driver:\n\n{output}", "KeyboardToggleWin",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                MessageBox.Show(error, "KeyboardToggleWin", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return;
        }

        Application.Run(new TrayApp(blocker));
    }
}
