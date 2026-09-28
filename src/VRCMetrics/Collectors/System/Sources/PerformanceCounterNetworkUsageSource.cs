using System.Diagnostics;
using VRCMetrics.Collectors.System.Utilities;

namespace VRCMetrics.Collectors.System.Sources;

/// <summary>
/// Reads per-interface throughput/packet rate from the "Network Interface"
/// Performance Counter category.
/// Source: https://learn.microsoft.com/windows-server/networking/technologies/network-subsystem/net-sub-performance-counters
///
/// Instances are enumerated once at construction; adapters added or removed
/// while the process is running are not picked up until restart (documented
/// limitation, see handoff notes).
/// </summary>
public sealed class PerformanceCounterNetworkUsageSource : INetworkUsageSource, IDisposable
{
    private const string Category = "Network Interface";

    private sealed record NetworkCounterSet(
        string Interface,
        PerformanceCounter RxBytesPerSec,
        PerformanceCounter TxBytesPerSec,
        PerformanceCounter RxPacketsPerSec,
        PerformanceCounter TxPacketsPerSec);

    private readonly IReadOnlyList<NetworkCounterSet> _interfaces;

    public PerformanceCounterNetworkUsageSource()
    {
        var interfaces = new List<NetworkCounterSet>();

        foreach (var instance in new PerformanceCounterCategory(Category).GetInstanceNames())
        {
            try
            {
                interfaces.Add(new NetworkCounterSet(
                    IdentifierSanitizer.Sanitize(instance),
                    Create(instance, "Bytes Received/sec"),
                    Create(instance, "Bytes Sent/sec"),
                    Create(instance, "Packets Received/sec"),
                    Create(instance, "Packets Sent/sec")));
            }
            catch (InvalidOperationException)
            {
                // Counter set unavailable for this instance; skip it, keep others.
            }
        }

        _interfaces = interfaces;
    }

    public IReadOnlyList<NetworkUsageSnapshot> Read()
    {
        var snapshots = new List<NetworkUsageSnapshot>(_interfaces.Count);
        foreach (var iface in _interfaces)
        {
            snapshots.Add(new NetworkUsageSnapshot(
                iface.Interface,
                TryRead(iface.RxBytesPerSec),
                TryRead(iface.TxBytesPerSec),
                TryRead(iface.RxPacketsPerSec),
                TryRead(iface.TxPacketsPerSec)));
        }

        return snapshots;
    }

    public void Dispose()
    {
        foreach (var iface in _interfaces)
        {
            iface.RxBytesPerSec.Dispose();
            iface.TxBytesPerSec.Dispose();
            iface.RxPacketsPerSec.Dispose();
            iface.TxPacketsPerSec.Dispose();
        }
    }

    private static PerformanceCounter Create(string instance, string counterName)
    {
        var counter = new PerformanceCounter(Category, counterName, instance, readOnly: true);
        try
        {
            counter.NextValue();
        }
        catch (InvalidOperationException)
        {
            // Priming failure is non-fatal; Read() retries per tick.
        }

        return counter;
    }

    private static double? TryRead(PerformanceCounter counter)
    {
        try
        {
            return NumericGuard.ClampNonNegative(counter.NextValue());
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }
}
