namespace VRCMetrics.Collectors.System;

public sealed record NetworkUsageSnapshot(
    string Interface,
    double? RxBytesPerSec,
    double? TxBytesPerSec,
    double? RxPacketsPerSec,
    double? TxPacketsPerSec);

/// <summary>
/// Hardware-dependent boundary for per-interface sampling. Abstracted so
/// <see cref="SystemCollector"/> can be tested without real Performance
/// Counters.
/// </summary>
public interface INetworkUsageSource
{
    IReadOnlyList<NetworkUsageSnapshot> Read();
}
