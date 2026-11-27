using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace KeyboardToggleWin;

public class TrayApp : ApplicationContext
{
    private readonly Settings _settings = Settings.Load();
    private readonly NotifyIcon _tray = new();
    private readonly ToolStripMenuItem _toggleItem = new();
    private readonly ToolStripMenuItem _autoStartItem = new("Start with Windows");
    private readonly ToolStripMenuItem _blockOnStartItem = new("Disable keyboard when the app starts");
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
        menu.Items.Add("Identify internal keyboard…", null, (_, _) => Identify());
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
        menu.Items.Add("Uninstall Interception driver…", null, (_, _) => UninstallDriver());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit (re-enables the keyboard)", null, (_, _) => Exit());

        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => Toggle();
        _tray.Visible = true;

        // Global hotkey Ctrl+Alt+K (from an external keyboard, since the internal one will be blocked)
        _hotkey = new HotkeyWindow(Toggle);

        // If the task exists, re-register it in case the .exe was moved.
        if (_autoStartItem.Checked) AutoStart.Enable();

        if (_settings.HardwareId is null) Identify();
        else if (_settings.BlockOnStart && _blocker.SetBlocked(true) == 0)
            _blocker.SetBlocked(false); // the identified keyboard is not present
        RefreshUi();
    }

    private void ToggleAutoStart()
    {
        var (ok, output) = _autoStartItem.Checked ? AutoStart.Disable() : AutoStart.Enable();
        if (!ok)
            MessageBox.Show($"Could not change the start-with-Windows setting:\n\n{output}", "KeyboardToggleWin",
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
                "The identified keyboard was not found. Please identify it again from the menu.",
                "KeyboardToggleWin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        else
        {
            _tray.ShowBalloonTip(1500, "KeyboardToggleWin",
                block ? "Internal keyboard DISABLED" : "Internal keyboard ENABLED", ToolTipIcon.Info);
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
            var msg = $"Keyboard detected:\n\n{hwid}\n\n" +
                      (looksExternal ? "Warning: this looks like a USB/external keyboard. " : "") +
                      "Use it as the internal keyboard?";
            if (MessageBox.Show(msg, "KeyboardToggleWin", MessageBoxButtons.YesNo,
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
        _toggleItem.Text = blocked ? "Enable internal keyboard" : "Disable internal keyboard";
        _tray.Text = blocked ? "Internal keyboard: DISABLED (Ctrl+Alt+K)" : "Internal keyboard: enabled (Ctrl+Alt+K)";
        var old = _tray.Icon;
        _tray.Icon = MakeIcon(blocked ? Color.IndianRed : Color.SeaGreen);
        old?.Dispose();
    }

    private void UninstallDriver()
    {
        if (MessageBox.Show("Uninstall the Interception driver? The app will close and start-with-Windows will be removed.",
                "KeyboardToggleWin", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        AutoStart.Disable();
        Exit();
        var (ok, output) = DriverInstaller.Run(install: false);
        if (ok) DriverInstaller.AskReboot("Driver uninstalled.");
        else MessageBox.Show($"Could not uninstall the driver:\n\n{output}", "KeyboardToggleWin",
            MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private void Exit()
    {
        _blocker.Dispose(); // closing the context makes the driver stop filtering
        _hotkey.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        ExitThread();
    }

    /// <summary>Drawn icon: rounded key, green (enabled) or red (disabled).</summary>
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
