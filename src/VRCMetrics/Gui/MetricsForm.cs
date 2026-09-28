using VRCMetrics.Gui.Theming;
using VRCMetrics.Models;

namespace VRCMetrics.Gui;

/// <summary>
/// Live dashboard: shows the latest <see cref="MetricSample"/> per series
/// (polled from <see cref="TrayApplicationContext"/> once per second, purely
/// on the UI thread) plus recent collector lifecycle log lines
/// (started/stopped/unavailable/recovered).
/// </summary>
public sealed class MetricsForm : Form
{
    private readonly TrayApplicationContext _context;
    private readonly DataGridView _grid;
    private readonly ListBox _logBox;
    private readonly System.Windows.Forms.Timer _refreshTimer;

    public MetricsForm(TrayApplicationContext context)
    {
        _context = context;

        Text = "VRCMetrics Dashboard";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(720, 480);
        MinimumSize = new Size(480, 320);
        DarkTitleBar.Apply(this);

        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            EnableHeadersVisualStyles = false,
            BackgroundColor = Color.White,
            GridColor = Color.FromArgb(230, 230, 230),
            ColumnHeadersDefaultCellStyle =
            {
                BackColor = Color.FromArgb(245, 245, 245),
                ForeColor = Color.FromArgb(60, 60, 60),
                Font = new Font(Font, FontStyle.Bold),
                Alignment = DataGridViewContentAlignment.MiddleLeft,
            },
            AlternatingRowsDefaultCellStyle = { BackColor = Color.FromArgb(249, 249, 249) },
            ColumnHeadersHeight = 32,
            RowTemplate = { Height = 24 },
        };
        _grid.Columns.Add("measurement", "Measurement");
        _grid.Columns.Add("tags", "Tags");
        _grid.Columns.Add("field", "Field");
        _grid.Columns.Add("value", "Value");

        _logBox = new ListBox
        {
            Dock = DockStyle.Bottom,
            Height = 120,
            HorizontalScrollbar = true,
            BorderStyle = BorderStyle.FixedSingle,
        };
        NativeVisualStyles.ApplyExplorerTheme(_logBox);


        var splitContainer = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
        };
        splitContainer.Panel1.Controls.Add(_grid);
        splitContainer.Panel2.Controls.Add(_logBox);

        Controls.Add(splitContainer);
        splitContainer.SplitterDistance = 320;

        _refreshTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        _refreshTimer.Tick += (_, _) => Refresh_Data();
        Shown += (_, _) =>
        {
            Refresh_Data();
            _refreshTimer.Start();
        };
        FormClosed += (_, _) => _refreshTimer.Stop();
    }

    private void Refresh_Data()
    {
        RefreshGrid();
        RefreshLogs();
    }

    private void RefreshGrid()
    {
        var samples = _context.CurrentSamples
            .OrderBy(s => s.Measurement, StringComparer.Ordinal)
            .ThenBy(s => string.Join(',', s.Tags.Select(t => $"{t.Key}={t.Value}")), StringComparer.Ordinal)
            .ToList();

        _grid.SuspendLayout();
        _grid.Rows.Clear();

        foreach (var sample in samples)
        {
            var tags = string.Join(", ", sample.Tags.Select(t => $"{t.Key}={t.Value}"));
            foreach (var field in sample.Fields.OrderBy(f => f.Key, StringComparer.Ordinal))
            {
                _grid.Rows.Add(sample.Measurement, tags, field.Key, FormatValue(field.Value));
            }
        }

        _grid.ResumeLayout();
    }

    private void RefreshLogs()
    {
        var logs = _context.RecentLogs;
        if (logs.Count == _logBox.Items.Count)
        {
            return;
        }

        _logBox.BeginUpdate();
        _logBox.Items.Clear();
        foreach (var line in logs)
        {
            _logBox.Items.Add(line);
        }

        if (_logBox.Items.Count > 0)
        {
            _logBox.TopIndex = _logBox.Items.Count - 1;
        }

        _logBox.EndUpdate();
    }

    private static string FormatValue(object value) => value switch
    {
        double d => d.ToString("0.###"),
        _ => value.ToString() ?? string.Empty,
    };

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // The dashboard is a view onto the always-running tray collector;
        // closing it hides the window instead of tearing anything down.
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        base.OnFormClosing(e);
    }
}
