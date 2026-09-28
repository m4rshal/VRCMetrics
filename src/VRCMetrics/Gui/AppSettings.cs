namespace VRCMetrics.Gui;

/// <summary>
/// User-editable configuration surface. Collector settings are limited to
/// what the current implementation can actually act on (one collector:
/// SystemCollector). The Influx* fields configure the generated Telegraf
/// config's `[[outputs.influxdb_v2]]` block (see
/// <see cref="Telegraf.TelegrafConfigGenerator"/>); VRCMetrics itself never
/// connects to InfluxDB, so these values are not "embedded" into the
/// collector, only into that generated file.
/// </summary>
public sealed class AppSettings
{
    public int IntervalMs { get; set; } = 1000;

    public bool SystemCollectorEnabled { get; set; } = true;

    public string InfluxUrl { get; set; } = "http://127.0.0.1:8086";

    public string InfluxToken { get; set; } = string.Empty;

    public string InfluxOrg { get; set; } = string.Empty;

    public string InfluxBucket { get; set; } = "vrcmetrics";
}
