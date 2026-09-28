namespace VRCMetrics.Gui;

/// <summary>
/// Modal settings editor. Only exposes settings the current implementation
/// can actually act on (collection interval, whether SystemCollector runs).
/// No Telegraf endpoint / additional collector toggles: those have no real
/// backing implementation yet (see docs/ARCHITECTURE.md Output boundary) and
/// would be dead settings if shown here.
/// </summary>
public sealed class SettingsForm : Form
{
    private readonly NumericUpDown _intervalInput;
    private readonly CheckBox _systemCollectorCheckbox;

    public AppSettings Result { get; private set; }

    public SettingsForm(AppSettings current)
    {
        Result = current;

        Text = "VRCMetrics Settings";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(340, 150);

        var intervalLabel = new Label
        {
            Text = "Collection interval (ms):",
            AutoSize = true,
            Location = new Point(12, 18),
        };

        _intervalInput = new NumericUpDown
        {
            Minimum = 250,
            Maximum = 60_000,
            Increment = 250,
            Value = Math.Clamp(current.IntervalMs, 250, 60_000),
            Location = new Point(180, 14),
            Width = 120,
        };

        _systemCollectorCheckbox = new CheckBox
        {
            Text = "SystemCollector enabled",
            Checked = current.SystemCollectorEnabled,
            AutoSize = true,
            Location = new Point(12, 52),
        };

        var okButton = new Button
        {
            Text = "OK",
            DialogResult = DialogResult.OK,
            Location = new Point(144, 100),
            Width = 80,
        };
        okButton.Click += (_, _) => ApplyAndClose();

        var cancelButton = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Location = new Point(232, 100),
            Width = 80,
        };

        Controls.AddRange([intervalLabel, _intervalInput, _systemCollectorCheckbox, okButton, cancelButton]);
        AcceptButton = okButton;
        CancelButton = cancelButton;
    }

    private void ApplyAndClose()
    {
        Result = new AppSettings
        {
            IntervalMs = (int)_intervalInput.Value,
            SystemCollectorEnabled = _systemCollectorCheckbox.Checked,
        };
    }
}
