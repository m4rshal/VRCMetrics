using System.Diagnostics;
using VRCMetrics.Collectors.System.Utilities;

namespace VRCMetrics.Collectors.System.Sources;

/// <summary>
/// Reads per-disk throughput/IOPS/latency/activity from the "PhysicalDisk"
/// Performance Counter category.
/// Source: https://learn.microsoft.com/windows/win32/wmisdk/physicaldisk-object
///
/// Instances are enumerated once at construction; disks added or removed
/// while the process is running are not picked up until restart (documented
/// limitation, see handoff notes).
/// </summary>
public sealed class PerformanceCounterDiskUsageSource : IDiskUsageSource, IDisposable
{
    private const string Category = "PhysicalDisk";

    private sealed record DiskCounterSet(
        string Disk,
        PerformanceCounter ReadBytesPerSec,
        PerformanceCounter WriteBytesPerSec,
        PerformanceCounter ReadsPerSec,
        PerformanceCounter WritesPerSec,
        PerformanceCounter ActiveTime,
        PerformanceCounter ReadLatency,
        PerformanceCounter WriteLatency);

    private readonly IReadOnlyList<DiskCounterSet> _disks;

    public PerformanceCounterDiskUsageSource()
    {
        var disks = new List<DiskCounterSet>();

        foreach (var instance in new PerformanceCounterCategory(Category).GetInstanceNames())
        {
            try
            {
                disks.Add(new DiskCounterSet(
                    IdentifierSanitizer.Sanitize(instance),
                    Create(instance, "Disk Read Bytes/sec"),
                    Create(instance, "Disk Write Bytes/sec"),
                    Create(instance, "Disk Reads/sec"),
                    Create(instance, "Disk Writes/sec"),
                    Create(instance, "% Disk Time"),
                    Create(instance, "Avg. Disk sec/Read"),
                    Create(instance, "Avg. Disk sec/Write")));
            }
            catch (InvalidOperationException)
            {
                // Counter set unavailable for this instance; skip it, keep others.
            }
        }

        _disks = disks;
    }

    public IReadOnlyList<DiskUsageSnapshot> Read()
    {
        var snapshots = new List<DiskUsageSnapshot>(_disks.Count);
        foreach (var disk in _disks)
        {
            snapshots.Add(new DiskUsageSnapshot(
                disk.Disk,
                TryReadNonNegative(disk.ReadBytesPerSec),
                TryReadNonNegative(disk.WriteBytesPerSec),
                TryReadNonNegative(disk.ReadsPerSec),
                TryReadNonNegative(disk.WritesPerSec),
                // "% Disk Time" is documented to legitimately exceed 100 on
                // multi-spindle/RAID volumes; only the lower bound is guarded.
                TryReadNonNegative(disk.ActiveTime),
                TryReadLatencyMs(disk.ReadLatency),
                TryReadLatencyMs(disk.WriteLatency)));
        }

        return snapshots;
    }

    public void Dispose()
    {
        foreach (var disk in _disks)
        {
            disk.ReadBytesPerSec.Dispose();
            disk.WriteBytesPerSec.Dispose();
            disk.ReadsPerSec.Dispose();
            disk.WritesPerSec.Dispose();
            disk.ActiveTime.Dispose();
            disk.ReadLatency.Dispose();
            disk.WriteLatency.Dispose();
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

    private static double? TryReadNonNegative(PerformanceCounter counter)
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

    private static double? TryReadLatencyMs(PerformanceCounter counter)
    {
        try
        {
            return NumericGuard.ClampNonNegative(UnitConversion.SecondsToMilliseconds(counter.NextValue()));
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }
}
