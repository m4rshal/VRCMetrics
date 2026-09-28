namespace VRCMetrics.Collectors.System;

public sealed record CpuCoreUsage(string Core, double? UsagePct);

public sealed record CpuUsageSnapshot(double? TotalUsagePct, IReadOnlyList<CpuCoreUsage> Cores);

/// <summary>
/// Hardware-dependent boundary for CPU usage sampling. Abstracted so
/// <see cref="SystemCollector"/> can be tested without real Performance
/// Counters.
/// </summary>
public interface ICpuUsageSource
{
    CpuUsageSnapshot Read();
}
