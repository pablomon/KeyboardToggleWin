namespace TecladoToggle;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Una sola instancia
        using var mutex = new Mutex(true, "TecladoToggle_SingleInstance", out var first);
        if (!first) return;

        ApplicationConfiguration.Initialize();

        var blocker = KeyboardBlocker.TryStart(Settings.Load().HardwareId, out var error, out var driverMissing);
        if (blocker is null)
        {
            if (driverMissing)
            {
                var answer = MessageBox.Show(
                    "Para bloquear el teclado al instante hace falta el driver Interception (se instala una sola vez).\n\n" +
                    "¿Instalarlo ahora?\n\n(Si ya lo instalaste, solo falta reiniciar Windows.)",
                    "TecladoToggle", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (answer == DialogResult.Yes)
                {
                    var (ok, output) = DriverInstaller.Run(install: true);
                    if (ok)
                        DriverInstaller.AskReboot("Driver instalado. Después de reiniciar, vuelve a abrir TecladoToggle.");
                    else
                        MessageBox.Show($"No se pudo instalar el driver:\n\n{output}", "TecladoToggle",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                MessageBox.Show(error, "TecladoToggle", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return;
        }

        Application.Run(new TrayApp(blocker));
    }
}
