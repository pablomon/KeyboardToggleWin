using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace TecladoToggle;

public class TrayApp : ApplicationContext
{
    private readonly Settings _settings = Settings.Load();
    private readonly NotifyIcon _tray = new();
    private readonly ToolStripMenuItem _toggleItem = new();
    private readonly ToolStripMenuItem _autoStartItem = new("Iniciar con Windows");
    private readonly ToolStripMenuItem _blockOnStartItem = new("Desactivar teclado al arrancar la app");
    private readonly KeyboardBlocker _blocker;
    private readonly HotkeyWindow _hotkey;

    public TrayApp(KeyboardBlocker blocker)
    {
        _blocker = blocker;

        var menu = new ContextMenuStrip();
        _toggleItem.Click += (_, _) => Toggle();
        _toggleItem.Font = new Font(_toggleItem.Font, FontStyle.Bold);
        menu.Items.Add(_toggleItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Identificar teclado interno…", null, (_, _) => Identify());
        _autoStartItem.Checked = AutoStart.IsEnabled();
        _autoStartItem.Click += (_, _) => ToggleAutoStart();
        menu.Items.Add(_autoStartItem);
        _blockOnStartItem.Checked = _settings.BlockOnStart;
        _blockOnStartItem.Click += (_, _) =>
        {
            _settings.BlockOnStart = _blockOnStartItem.Checked = !_blockOnStartItem.Checked;
            _settings.Save();
        };
        menu.Items.Add(_blockOnStartItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Desinstalar driver Interception…", null, (_, _) => UninstallDriver());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Salir (reactiva el teclado)", null, (_, _) => Exit());

        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => Toggle();
        _tray.Visible = true;

        // Atajo global Ctrl+Alt+K (desde un teclado externo, ya que el interno estará bloqueado)
        _hotkey = new HotkeyWindow(Toggle);

        // Si la tarea existe, se vuelve a registrar por si el .exe ha cambiado de carpeta.
        if (_autoStartItem.Checked) AutoStart.Enable();

        if (_settings.HardwareId is null) Identify();
        else if (_settings.BlockOnStart && _blocker.SetBlocked(true) == 0)
            _blocker.SetBlocked(false); // el teclado identificado no está presente
        RefreshUi();
    }

    private void ToggleAutoStart()
    {
        var (ok, output) = _autoStartItem.Checked ? AutoStart.Disable() : AutoStart.Enable();
        if (!ok)
            MessageBox.Show($"No se pudo cambiar el autoarranque:\n\n{output}", "TecladoToggle",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        _autoStartItem.Checked = AutoStart.IsEnabled();
    }

    private void Toggle()
    {
        if (_settings.HardwareId is null)
        {
            Identify();
            return;
        }

        var block = !_blocker.IsBlocked;
        var count = _blocker.SetBlocked(block);
        if (block && count == 0)
        {
            _blocker.SetBlocked(false);
            MessageBox.Show(
                "No encuentro el teclado identificado. Vuelve a identificarlo desde el menú.",
                "TecladoToggle", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        else
        {
            _tray.ShowBalloonTip(1500, "TecladoToggle",
                block ? "Teclado interno DESACTIVADO" : "Teclado interno ACTIVADO", ToolTipIcon.Info);
        }
        RefreshUi();
    }

    private void Identify()
    {
        var wasBlocked = _blocker.IsBlocked;
        if (wasBlocked) _blocker.SetBlocked(false);

        using var f = new IdentifyForm(_blocker);
        if (f.ShowDialog() == DialogResult.OK && f.DetectedHwid is { } hwid)
        {
            var looksExternal = hwid.StartsWith(@"HID\VID_", StringComparison.OrdinalIgnoreCase) ||
                                hwid.StartsWith(@"USB\", StringComparison.OrdinalIgnoreCase);
            var msg = $"Teclado detectado:\n\n{hwid}\n\n" +
                      (looksExternal ? "Ojo: parece un teclado USB/externo. " : "") +
                      "¿Usar este como teclado interno?";
            if (MessageBox.Show(msg, "TecladoToggle", MessageBoxButtons.YesNo,
                    looksExternal ? MessageBoxIcon.Warning : MessageBoxIcon.Question) == DialogResult.Yes)
            {
                _settings.HardwareId = hwid;
                _settings.Save();
                _blocker.SetTarget(hwid);
            }
        }
        else if (wasBlocked)
        {
            _blocker.SetBlocked(true);
        }
        RefreshUi();
    }

    private void RefreshUi()
    {
        var blocked = _blocker.IsBlocked;
        _toggleItem.Text = blocked ? "Activar teclado interno" : "Desactivar teclado interno";
        _tray.Text = blocked ? "Teclado interno: DESACTIVADO (Ctrl+Alt+K)" : "Teclado interno: activo (Ctrl+Alt+K)";
        var old = _tray.Icon;
        _tray.Icon = MakeIcon(blocked ? Color.IndianRed : Color.SeaGreen);
        old?.Dispose();
    }

    private void UninstallDriver()
    {
        if (MessageBox.Show("¿Desinstalar el driver Interception? La app se cerrará y se quitará el autoarranque.",
                "TecladoToggle", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        AutoStart.Disable();
        Exit();
        var (ok, output) = DriverInstaller.Run(install: false);
        if (ok) DriverInstaller.AskReboot("Driver desinstalado.");
        else MessageBox.Show($"No se pudo desinstalar el driver:\n\n{output}", "TecladoToggle",
            MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private void Exit()
    {
        _blocker.Dispose(); // al cerrar el contexto, el driver deja de filtrar
        _hotkey.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        ExitThread();
    }

    /// <summary>Icono dibujado: tecla redondeada verde (activo) o roja (desactivado).</summary>
    private static Icon MakeIcon(Color color)
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var path = new GraphicsPath();
            var r = new Rectangle(2, 6, 28, 20);
            const int rad = 6;
            path.AddArc(r.X, r.Y, rad, rad, 180, 90);
            path.AddArc(r.Right - rad, r.Y, rad, rad, 270, 90);
            path.AddArc(r.Right - rad, r.Bottom - rad, rad, rad, 0, 90);
            path.AddArc(r.X, r.Bottom - rad, rad, rad, 90, 90);
            path.CloseFigure();
            using var brush = new SolidBrush(color);
            g.FillPath(brush, path);
            using var white = new SolidBrush(Color.White);
            for (var row = 0; row < 2; row++)
                for (var col = 0; col < 5; col++)
                    g.FillRectangle(white, 6 + col * 4.5f, 10 + row * 5, 3, 3);
            g.FillRectangle(white, 9, 20, 14, 3);
        }
        var h = bmp.GetHicon();
        var icon = (Icon)Icon.FromHandle(h).Clone();
        DestroyIcon(h);
        return icon;
    }

    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr hIcon);

    private sealed class HotkeyWindow : NativeWindow, IDisposable
    {
        private const int WM_HOTKEY = 0x0312, MOD_ALT = 0x1, MOD_CONTROL = 0x2, MOD_NOREPEAT = 0x4000, ID = 1;
        private readonly Action _onHotkey;

        [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, int mods, int vk);
        [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        public HotkeyWindow(Action onHotkey)
        {
            _onHotkey = onHotkey;
            CreateHandle(new CreateParams());
            RegisterHotKey(Handle, ID, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, (int)Keys.K);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY && m.WParam == ID) _onHotkey();
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            UnregisterHotKey(Handle, ID);
            DestroyHandle();
        }
    }
}
