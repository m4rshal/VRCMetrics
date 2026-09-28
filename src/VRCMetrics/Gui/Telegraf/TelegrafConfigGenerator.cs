using System.Reflection;

namespace VRCMetrics.Gui.Telegraf;

/// <summary>
/// Resolves the repository's `config/telegraf.example.conf` template
/// (embedded as a resource so it travels with the published exe) against
/// live settings, and writes it next to the user's settings file.
///
/// VRCMetrics never opens a connection to InfluxDB itself: this only
/// produces the config file Telegraf's own `execd`/`influxdb_v2` plugins
/// read, matching docs/ARCHITECTURE.md's Output boundary.
///
/// Known gap: the generated `[[inputs.execd]]` command points at this exe,
/// but VRCMetrics does not yet emit Influx Line Protocol on stdout (only
/// the `--console` debug path exists, which writes human-readable text to
/// stderr). The `[[outputs.influxdb_v2]]` section this produces is fully
/// usable once that output stage exists.
/// </summary>
public static class TelegrafConfigGenerator
{
    private const string ResourceName = "VRCMetrics.telegraf.example.conf";

    public static string OutputPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "VRCMetrics",
        "telegraf.conf");

    public static string Render(AppSettings settings)
    {
        var template = ReadTemplate();
        var exePath = Environment.ProcessPath ?? "VRCMetrics.exe";

        return template
            .Replace("${VRCMETRICS_EXE}", EscapeTomlString(exePath))
            .Replace("${INFLUX_URL}", EscapeTomlString(settings.InfluxUrl))
            .Replace("${INFLUX_TOKEN}", EscapeTomlString(settings.InfluxToken))
            .Replace("${INFLUX_ORG}", EscapeTomlString(settings.InfluxOrg))
            .Replace("${INFLUX_BUCKET}", EscapeTomlString(settings.InfluxBucket));
    }

    /// <summary>
    /// The template embeds substitutions inside TOML basic (double-quoted)
    /// strings, where backslash and `"` are escape introducers. A raw
    /// Windows path such as C:\Users\... would otherwise produce invalid
    /// TOML (e.g. `\U` is parsed as a Unicode escape) that Telegraf fails
    /// to parse.
    /// </summary>
    private static string EscapeTomlString(string value) =>
        value.Replace("\\", "\\\\").Replace("\"", "\\\"");

    public static string Write(AppSettings settings)
    {
        var resolved = Render(settings);

        var directory = Path.GetDirectoryName(OutputPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(OutputPath, resolved);
        return OutputPath;
    }

    private static string ReadTemplate()
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{ResourceName}' not found.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
