namespace VRCMetrics.Models;

public sealed record MetricSample(
    string Measurement,
    IReadOnlyDictionary<string, string> Tags,
    IReadOnlyDictionary<string, object> Fields,
    DateTimeOffset Timestamp);
