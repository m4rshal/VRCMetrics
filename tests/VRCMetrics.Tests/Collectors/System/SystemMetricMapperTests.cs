using VRCMetrics.Collectors.System;
using Xunit;

namespace VRCMetrics.Tests.Collectors.System;

public sealed class SystemMetricMapperTests
{
    private static readonly DateTimeOffset Timestamp = new(2026, 9, 28, 12, 0, 0, TimeSpan.Zero);
    private const string Host = "test-host";

    [Fact]
    public void MapSystemTotal_AllValuesPresent_ProducesAllFieldsAndComputesUsedBytes()
    {
        var memory = new MemoryUsageSnapshot(
            RamTotalBytes: 16_000_000_000L,
            RamAvailableBytes: 6_000_000_000L,
            RamUsagePct: 62.5d,
            CommitUsedBytes: 20_000_000_000L,
            CommitLimitBytes: 32_000_000_000L,
            PagefileUsedBytes: 4_000_000_000L);

        var sample = SystemMetricMapper.MapSystemTotal(memory, cpuTotalPct: 12.3d, Host, Timestamp);

        Assert.NotNull(sample);
        Assert.Equal("system", sample!.Measurement);
        Assert.Equal(Host, sample.Tags["host"]);
        Assert.False(sample.Tags.ContainsKey("core"));
        Assert.Equal(12.3d, sample.Fields["cpu_usage_pct"]);
        Assert.Equal(16_000_000_000L, sample.Fields["ram_total_bytes"]);
        Assert.Equal(6_000_000_000L, sample.Fields["ram_available_bytes"]);
        Assert.Equal(10_000_000_000L, sample.Fields["ram_used_bytes"]);
        Assert.Equal(62.5d, sample.Fields["ram_usage_pct"]);
        Assert.Equal(20_000_000_000L, sample.Fields["commit_used_bytes"]);
        Assert.Equal(32_000_000_000L, sample.Fields["commit_limit_bytes"]);
        Assert.Equal(4_000_000_000L, sample.Fields["pagefile_used_bytes"]);
    }

    [Fact]
    public void MapSystemTotal_EverythingMissing_ReturnsNull()
    {
        var memory = new MemoryUsageSnapshot(null, null, null, null, null, null);

        var sample = SystemMetricMapper.MapSystemTotal(memory, cpuTotalPct: null, Host, Timestamp);

        Assert.Null(sample);
    }

    [Fact]
    public void MapSystemTotal_RamAvailableMissing_OmitsRamUsedBytesButKeepsOthers()
    {
        var memory = new MemoryUsageSnapshot(
            RamTotalBytes: 16_000_000_000L,
            RamAvailableBytes: null,
            RamUsagePct: null,
            CommitUsedBytes: null,
            CommitLimitBytes: null,
            PagefileUsedBytes: null);

        var sample = SystemMetricMapper.MapSystemTotal(memory, cpuTotalPct: null, Host, Timestamp);

        Assert.NotNull(sample);
        Assert.Equal(16_000_000_000L, sample!.Fields["ram_total_bytes"]);
        Assert.False(sample.Fields.ContainsKey("ram_used_bytes"));
        Assert.False(sample.Fields.ContainsKey("cpu_usage_pct"));
    }

    [Fact]
    public void MapCpuCores_SkipsCoresWithMissingUsage_AndTagsCoreId()
    {
        var cores = new[]
        {
            new CpuCoreUsage("0", 10d),
            new CpuCoreUsage("1", null),
            new CpuCoreUsage("2", 30d),
        };

        var samples = SystemMetricMapper.MapCpuCores(cores, Host, Timestamp).ToList();

        Assert.Equal(2, samples.Count);
        Assert.All(samples, s => Assert.Equal("system", s.Measurement));
        Assert.Equal("0", samples[0].Tags["core"]);
        Assert.Equal(10d, samples[0].Fields["cpu_usage_pct"]);
        Assert.Equal("2", samples[1].Tags["core"]);
        Assert.Equal(30d, samples[1].Fields["cpu_usage_pct"]);
    }

    [Fact]
    public void MapDisks_OmitsDisksWithNoAvailableFields_AndTagsDiskId()
    {
        var disks = new[]
        {
            new DiskUsageSnapshot("0 C:", 100d, 200d, 10d, 20d, 5d, 1.5d, 2.5d),
            new DiskUsageSnapshot("1 D:", null, null, null, null, null, null, null),
        };

        var samples = SystemMetricMapper.MapDisks(disks, Host, Timestamp).ToList();

        Assert.Single(samples);
        var sample = samples[0];
        Assert.Equal("disk", sample.Measurement);
        Assert.Equal("0 C:", sample.Tags["disk"]);
        Assert.Equal(Host, sample.Tags["host"]);
        Assert.Equal(100d, sample.Fields["read_bytes_sec"]);
        Assert.Equal(1.5d, sample.Fields["read_latency_ms"]);
    }

    [Fact]
    public void MapNetworks_OmitsInterfacesWithNoAvailableFields_AndTagsInterfaceId()
    {
        var interfaces = new[]
        {
            new NetworkUsageSnapshot("Ethernet", 1000d, 2000d, 10d, 20d),
            new NetworkUsageSnapshot("Loopback", null, null, null, null),
        };

        var samples = SystemMetricMapper.MapNetworks(interfaces, Host, Timestamp).ToList();

        Assert.Single(samples);
        var sample = samples[0];
        Assert.Equal("network", sample.Measurement);
        Assert.Equal("Ethernet", sample.Tags["interface"]);
        Assert.Equal(1000d, sample.Fields["rx_bytes_sec"]);
        Assert.Equal(20d, sample.Fields["tx_packets_sec"]);
    }
}
