namespace KeyboardToggleWin;

/// <summary>Window that waits for the user to press a key on the internal keyboard.</summary>
public class IdentifyForm : Form
{
    private readonly KeyboardBlocker _blocker;
    public string? DetectedHwid { get; private set; }

    public IdentifyForm(KeyboardBlocker blocker)
    {
        _blocker = blocker;
        Text = "Identify internal keyboard";
        Width = 460; Height = 170;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        TopMost = true;

        var label = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font(Font.FontFamily, 11),
            Text = "Press any key on the laptop's\nBUILT-IN keyboard…",
        };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Dock = DockStyle.Bottom, Height = 32 };
        Controls.Add(label);
        Controls.Add(cancel);
        CancelButton = cancel;

        _blocker.Detected += OnDetected;
        Shown += (_, _) => _blocker.StartDetect();
        FormClosed += (_, _) =>
        {
            _blocker.Detected -= OnDetected;
            _blocker.CancelDetect();
        };
    }

    private void OnDetected(string hwid) => BeginInvoke(() =>
    {
        DetectedHwid = hwid;
        DialogResult = DialogResult.OK;
        Close();
    });
}
