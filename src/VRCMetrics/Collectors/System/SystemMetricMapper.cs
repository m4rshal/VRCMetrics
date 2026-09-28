using VRCMetrics.Models;

namespace VRCMetrics.Collectors.System;

/// <summary>
/// Pure mapping from hardware snapshots to <see cref="MetricSample"/>.
/// Contains no hardware dependency; fully unit-testable.
/// Field/measurement/tag names follow docs/METRICS.md.
/// </summary>
public static class SystemMetricMapper
{
    private const string SystemMeasurement = "system";
    private const string DiskMeasurement = "disk";
    private const string NetworkMeasurement = "network";

    public static MetricSample? MapSystemTotal(
        MemoryUsageSnapshot memory,
        double? cpuTotalPct,
        string host,
        DateTimeOffset timestamp)
    {
        var fields = new Dictionary<string, object>();

        AddIfPresent(fields, "cpu_usage_pct", cpuTotalPct);
        AddIfPresent(fields, "ram_total_bytes", memory.RamTotalBytes);
        AddIfPresent(fields, "ram_available_bytes", memory.RamAvailableBytes);

        if (memory.RamTotalBytes is { } total && memory.RamAvailableBytes is { } available)
        {
            fields["ram_used_bytes"] = total - available;
        }

        AddIfPresent(fields, "ram_usage_pct", memory.RamUsagePct);
        AddIfPresent(fields, "commit_used_bytes", memory.CommitUsedBytes);
        AddIfPresent(fields, "commit_limit_bytes", memory.CommitLimitBytes);
        AddIfPresent(fields, "pagefile_used_bytes", memory.PagefileUsedBytes);

        if (fields.Count == 0)
        {
            return null;
        }

        return new MetricSample(
            SystemMeasurement,
            new Dictionary<string, string> { ["host"] = host },
            fields,
            timestamp);
    }

    public static IEnumerable<MetricSample> MapCpuCores(
        IReadOnlyList<CpuCoreUsage> cores,
        string host,
        DateTimeOffset timestamp)
    {
        foreach (var core in cores)
        {
            if (core.UsagePct is not { } pct)
            {
                continue;
            }

            yield return new MetricSample(
                SystemMeasurement,
                new Dictionary<string, string> { ["host"] = host, ["core"] = core.Core },
                new Dictionary<string, object> { ["cpu_usage_pct"] = pct },
                timestamp);
        }
    }

    public static IEnumerable<MetricSample> MapDisks(
        IReadOnlyList<DiskUsageSnapshot> disks,
        string host,
        DateTimeOffset timestamp)
    {
        foreach (var disk in disks)
        {
            var fields = new Dictionary<string, object>();
            AddIfPresent(fields, "read_bytes_sec", disk.ReadBytesPerSec);
            AddIfPresent(fields, "write_bytes_sec", disk.WriteBytesPerSec);
            AddIfPresent(fields, "read_iops", disk.ReadIops);
            AddIfPresent(fields, "write_iops", disk.WriteIops);
            AddIfPresent(fields, "active_pct", disk.ActivePct);
            AddIfPresent(fields, "read_latency_ms", disk.ReadLatencyMs);
            AddIfPresent(fields, "write_latency_ms", disk.WriteLatencyMs);

            if (fields.Count == 0)
            {
                continue;
            }

            yield return new MetricSample(
                DiskMeasurement,
                new Dictionary<string, string> { ["host"] = host, ["disk"] = disk.Disk },
                fields,
                timestamp);
        }
    }

    public static IEnumerable<MetricSample> MapNetworks(
        IReadOnlyList<NetworkUsageSnapshot> interfaces,
        string host,
        DateTimeOffset timestamp)
    {
        foreach (var iface in interfaces)
        {
            var fields = new Dictionary<string, object>();
            AddIfPresent(fields, "rx_bytes_sec", iface.RxBytesPerSec);
            AddIfPresent(fields, "tx_bytes_sec", iface.TxBytesPerSec);
            AddIfPresent(fields, "rx_packets_sec", iface.RxPacketsPerSec);
            AddIfPresent(fields, "tx_packets_sec", iface.TxPacketsPerSec);

            if (fields.Count == 0)
            {
                continue;
            }

            yield return new MetricSample(
                NetworkMeasurement,
                new Dictionary<string, string> { ["host"] = host, ["interface"] = iface.Interface },
                fields,
                timestamp);
        }
    }

    private static void AddIfPresent(IDictionary<string, object> fields, string key, double? value)
    {
        if (value is { } v)
        {
            fields[key] = v;
        }
    }

    private static void AddIfPresent(IDictionary<string, object> fields, string key, long? value)
    {
        if (value is { } v)
        {
            fields[key] = v;
        }
    }
}
