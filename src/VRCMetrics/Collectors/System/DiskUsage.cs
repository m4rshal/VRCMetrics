namespace VRCMetrics.Collectors.System;

public sealed record DiskUsageSnapshot(
    string Disk,
    double? ReadBytesPerSec,
    double? WriteBytesPerSec,
    double? ReadIops,
    double? WriteIops,
    double? ActivePct,
    double? ReadLatencyMs,
    double? WriteLatencyMs);

/// <summary>
/// Hardware-dependent boundary for per-disk sampling. Abstracted so
/// <see cref="SystemCollector"/> can be tested without real Performance
/// Counters.
/// </summary>
public interface IDiskUsageSource
{
    IReadOnlyList<DiskUsageSnapshot> Read();
}
