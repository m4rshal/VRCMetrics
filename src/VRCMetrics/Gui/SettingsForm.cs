using VRCMetrics.Gui.Telegraf;
using VRCMetrics.Gui.Theming;

namespace VRCMetrics.Gui;

/// <summary>
/// Modal settings editor.
///
/// Collector group exposes only what the current implementation can act on
/// (collection interval, whether SystemCollector runs).
///
/// Telegraf/InfluxDB group edits the values <see cref="TelegrafConfigGenerator"/>
/// substitutes into the generated `telegraf.conf`'s `[[outputs.influxdb_v2]]`
/// block. VRCMetrics itself never opens a connection to InfluxDB (see
/// docs/ARCHITECTURE.md Output boundary) - these values are not embedded
/// into the collector, only into that generated file.
/// </summary>
public sealed class SettingsForm : Form
{
    private readonly NumericUpDown _intervalInput;
    private readonly CheckBox _systemCollectorCheckbox;
    private readonly TextBox _influxUrlInput;
    private readonly TextBox _influxTokenInput;
    private readonly TextBox _influxOrgInput;
    private readonly TextBox _influxBucketInput;

    public AppSettings Result { get; private set; }

    public SettingsForm(AppSettings current)
    {
        Result = current;

        Text = "VRCMetrics Settings";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(420, 360);
        DarkTitleBar.Apply(this);

        var collectorGroup = new GroupBox
        {
            Text = "Collector",
            Location = new Point(12, 12),
            Size = new Size(396, 90),
        };

        var intervalLabel = new Label { Text = "Collection interval (ms):", AutoSize = true, Location = new Point(12, 28) };
        _intervalInput = new NumericUpDown
        {
            Minimum = 250,
            Maximum = 60_000,
            Increment = 250,
            Value = Math.Clamp(current.IntervalMs, 250, 60_000),
            Location = new Point(220, 24),
            Width = 140,
        };
        _systemCollectorCheckbox = new CheckBox
        {
            Text = "SystemCollector enabled",
            Checked = current.SystemCollectorEnabled,
            AutoSize = true,
            Location = new Point(12, 58),
        };
        collectorGroup.Controls.AddRange([intervalLabel, _intervalInput, _systemCollectorCheckbox]);

        var telegrafGroup = new GroupBox
        {
            Text = "Telegraf / InfluxDB Output",
            Location = new Point(12, 112),
            Size = new Size(396, 190),
        };

        var urlLabel = new Label { Text = "Influx URL:", AutoSize = true, Location = new Point(12, 28) };
        _influxUrlInput = new TextBox { Text = current.InfluxUrl, Location = new Point(120, 25), Width = 260 };

        var tokenLabel = new Label { Text = "Token:", AutoSize = true, Location = new Point(12, 58) };
        _influxTokenInput = new TextBox { Text = current.InfluxToken, Location = new Point(120, 55), Width = 260, UseSystemPasswordChar = true };

        var orgLabel = new Label { Text = "Organization:", AutoSize = true, Location = new Point(12, 88) };
        _influxOrgInput = new TextBox { Text = current.InfluxOrg, Location = new Point(120, 85), Width = 260 };

        var bucketLabel = new Label { Text = "Bucket:", AutoSize = true, Location = new Point(12, 118) };
        _influxBucketInput = new TextBox { Text = current.InfluxBucket, Location = new Point(120, 115), Width = 260 };

        var note = new Label
        {
            Text = $"VRCMetrics does not connect to InfluxDB directly. Saving writes\n{TelegrafConfigGenerator.OutputPath}\nfor Telegraf to read.",
            AutoSize = false,
            Location = new Point(12, 145),
            Size = new Size(372, 40),
            ForeColor = Color.Gray,
            Font = new Font(Font.FontFamily, 7.5f),
        };

        telegrafGroup.Controls.AddRange([urlLabel, _influxUrlInput, tokenLabel, _influxTokenInput, orgLabel, _influxOrgInput, bucketLabel, _influxBucketInput, note]);

        var okButton = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(228, 314), Width = 88 };
        okButton.Click += (_, _) => ApplyAndClose();

        var cancelButton = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(320, 314), Width = 88 };

        Controls.AddRange([collectorGroup, telegrafGroup, okButton, cancelButton]);
        AcceptButton = okButton;
        CancelButton = cancelButton;
    }

    private void ApplyAndClose()
    {
        Result = new AppSettings
        {
            IntervalMs = (int)_intervalInput.Value,
            SystemCollectorEnabled = _systemCollectorCheckbox.Checked,
            InfluxUrl = _influxUrlInput.Text.Trim(),
            InfluxToken = _influxTokenInput.Text,
            InfluxOrg = _influxOrgInput.Text.Trim(),
            InfluxBucket = _influxBucketInput.Text.Trim(),
        };
    }
}
