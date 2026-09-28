namespace VRCMetrics.Collectors.System;

public sealed record MemoryUsageSnapshot(
    long? RamTotalBytes,
    long? RamAvailableBytes,
    double? RamUsagePct,
    long? CommitUsedBytes,
    long? CommitLimitBytes,
    long? PagefileUsedBytes);

/// <summary>
/// Hardware-dependent boundary for RAM / commit / page file sampling.
/// Abstracted so <see cref="SystemCollector"/> can be tested without real
/// Win32 APIs / WMI.
/// </summary>
public interface IMemoryUsageSource
{
    MemoryUsageSnapshot Read();
}
