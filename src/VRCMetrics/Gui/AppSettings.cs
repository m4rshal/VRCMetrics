namespace VRCMetrics.Gui;

/// <summary>
/// User-editable configuration surface. Deliberately limited to what the
/// current implementation can actually act on: there is exactly one
/// collector (SystemCollector) and no output pipeline yet, so there is no
/// Telegraf endpoint / additional collector toggle to expose here without
/// it being a dead setting.
/// </summary>
public sealed class AppSettings
{
    public int IntervalMs { get; set; } = 1000;

    public bool SystemCollectorEnabled { get; set; } = true;
}
