namespace TecladoToggle;

/// <summary>Ventana que espera a que el usuario pulse una tecla del teclado interno.</summary>
public class IdentifyForm : Form
{
    private readonly KeyboardBlocker _blocker;
    public string? DetectedHwid { get; private set; }

    public IdentifyForm(KeyboardBlocker blocker)
    {
        _blocker = blocker;
        Text = "Identificar teclado interno";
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
            Text = "Pulsa cualquier tecla del teclado\nINTEGRADO del portátil…",
        };
        var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Dock = DockStyle.Bottom, Height = 32 };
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
