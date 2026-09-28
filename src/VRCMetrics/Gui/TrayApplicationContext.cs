using VRCMetrics.Collectors;
using VRCMetrics.Collectors.System;
using VRCMetrics.Collectors.System.Sources;
using VRCMetrics.Gui.Telegraf;
using VRCMetrics.Gui.Theming;
using VRCMetrics.Models;
using VRCMetrics.Services;

namespace VRCMetrics.Gui;

/// <summary>
/// Owns the tray icon, the always-running <see cref="CollectorHost"/>, and
/// the optional dashboard/settings windows. This is the GUI process's
/// entire lifetime: created once in Program.cs and disposed on Exit.
/// </summary>
public sealed class TrayApplicationContext : ApplicationContext
{
    private const int MaxRecentLogs = 200;

    private readonly NotifyIcon _trayIcon;
    private readonly Icon _trayIconGlyph;
    private readonly ToolStripMenuItem _statusMenuItem;
    private readonly System.Windows.Forms.Timer _statusTimer;
    private readonly object _logLock = new();
    private readonly List<string> _recentLogs = [];

    private AppSettings _settings;
    private LatestSampleStore? _sampleStore;
    private CollectorHost? _host;
    private CancellationTokenSource? _hostCts;
    private Task? _hostTask;

    private MetricsForm? _metricsForm;

    public TrayApplicationContext()
    {
        _settings = AppSettingsStore.Load();

        _statusMenuItem = new ToolStripMenuItem("Status: starting...") { Enabled = false };
        var dashboardItem = new ToolStripMenuItem("Dashboard", null, (_, _) => ShowDashboard());
        var settingsItem = new ToolStripMenuItem("Settings", null, (_, _) => ShowSettings());
        var exitItem = new ToolStripMenuItem("Exit", null, (_, _) => _ = ExitApplicationAsync());

        var accent = AccentColor.GetAccentColor();

        var menu = new ContextMenuStrip
        {
            Renderer = new ToolStripProfessionalRenderer(new AccentColorTable(accent)),
        };
        menu.Items.Add(_statusMenuItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(dashboardItem);
        menu.Items.Add(settingsItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exitItem);

        _trayIconGlyph = TrayIconFactory.CreateMonogramIcon(accent);
        _trayIcon = new NotifyIcon
        {
            Icon = _trayIconGlyph,
            Text = "VRCMetrics",
            Visible = true,
            ContextMenuStrip = menu,
        };
        _trayIcon.DoubleClick += (_, _) => ShowDashboard();

        _statusTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        _statusTimer.Tick += (_, _) => RefreshStatus();
        _statusTimer.Start();

        StartCollector();
    }

    public IReadOnlyList<MetricSample> CurrentSamples => _sampleStore?.Snapshot() ?? [];

    public IReadOnlyList<string> RecentLogs
    {
        get
        {
            lock (_logLock)
            {
                return _recentLogs.ToArray();
            }
        }
    }

    private void StartCollector()
    {
        _sampleStore = new LatestSampleStore();

        var collectors = new List<IMetricCollector>();
        if (_settings.SystemCollectorEnabled)
        {
            collectors.Add(new SystemCollector(
                new PerformanceCounterCpuUsageSource(),
                new Win32MemoryUsageSource(),
                new PerformanceCounterDiskUsageSource(),
                new PerformanceCounterNetworkUsageSource(),
                interval: TimeSpan.FromMilliseconds(_settings.IntervalMs),
                logWarning: message => AppendLog($"WARN {message}"),
                logInformation: AppendLog));
        }

        _host = new CollectorHost(collectors, _sampleStore);
        _hostCts = new CancellationTokenSource();
        _hostTask = _host.RunAsync(_hostCts.Token);

        AppendLog(collectors.Count > 0
            ? $"Collector host started ({_settings.IntervalMs}ms interval)."
            : "Collector host started with no collectors enabled.");
    }

    private async Task StopCollectorAsync()
    {
        if (_hostCts is null || _hostTask is null)
        {
            return;
        }

        _hostCts.Cancel();
        try
        {
            await _hostTask.ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            AppendLog($"WARN Collector host shutdown reported: {ex.Message}");
        }
        finally
        {
            _hostCts.Dispose();
            _hostCts = null;
            _hostTask = null;
            _host = null;
            _sampleStore?.Clear();
        }
    }

    private void AppendLog(string message)
    {
        var line = $"{DateTimeOffset.Now:HH:mm:ss} {message}";
        lock (_logLock)
        {
            _recentLogs.Add(line);
            if (_recentLogs.Count > MaxRecentLogs)
            {
                _recentLogs.RemoveAt(0);
            }
        }
    }

    private void RefreshStatus()
    {
        var samples = CurrentSamples;
        var running = _hostTask is { IsCompleted: false };
        var hasSystemSample = samples.Any(s => s.Measurement == "system" && !s.Tags.ContainsKey("core"));

        var statusText = !running
            ? "Status: stopped"
            : hasSystemSample
                ? "Status: running"
                : "Status: running (no data yet)";

        _statusMenuItem.Text = statusText;
        _trayIcon.Text = $"VRCMetrics - {statusText["Status: ".Length..]}";
    }

    private void ShowDashboard()
    {
        if (_metricsForm is null || _metricsForm.IsDisposed)
        {
            _metricsForm = new MetricsForm(this);
        }

        _metricsForm.Show();
        _metricsForm.WindowState = FormWindowState.Normal;
        _metricsForm.Activate();
    }

    private void ShowSettings()
    {
        using var form = new SettingsForm(_settings);
        if (form.ShowDialog() != DialogResult.OK)
        {
            return;
        }

        _ = ApplySettingsAsync(form.Result);
    }

    private async Task ApplySettingsAsync(AppSettings newSettings)
    {
        AppSettingsStore.Save(newSettings);
        _settings = newSettings;

        var telegrafConfigPath = TelegrafConfigGenerator.Write(newSettings);
        AppendLog($"Telegraf config written to {telegrafConfigPath}.");

        AppendLog("Settings changed; restarting collector host.");
        await StopCollectorAsync().ConfigureAwait(true);
        StartCollector();
    }

    private async Task ExitApplicationAsync()
    {
        _statusTimer.Stop();
        await StopCollectorAsync().ConfigureAwait(true);

        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        TrayIconFactory.Destroy(_trayIconGlyph);
        _metricsForm?.Dispose();

        ExitThread();
    }
}
