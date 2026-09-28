using System.Threading.Channels;
using VRCMetrics.Collectors.System;
using VRCMetrics.Models;
using VRCMetrics.Tests.Collectors.System.Fakes;
using Xunit;

namespace VRCMetrics.Tests.Collectors.System;

public sealed class SystemCollectorTests
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMilliseconds(20);

    [Fact]
    public async Task RunAsync_WritesMappedSamplesEveryTick_UntilCancelled()
    {
        var cpu = new FakeCpuUsageSource(() => new CpuUsageSnapshot(10d, [new CpuCoreUsage("0", 10d)]));
        var memory = new FakeMemoryUsageSource(() => new MemoryUsageSnapshot(100L, 40L, 60d, 50L, 200L, 10L));
        var disk = new FakeDiskUsageSource(() => [new DiskUsageSnapshot("0 C:", 1d, 2d, 3d, 4d, 5d, 6d, 7d)]);
        var network = new FakeNetworkUsageSource(() => [new NetworkUsageSnapshot("Ethernet", 1d, 2d, 3d, 4d)]);

        var collector = new SystemCollector(
            cpu, memory, disk, network,
            host: "test-host",
            interval: TickInterval,
            logWarning: _ => { },
            logInformation: _ => { });

        var samples = await RunForAsync(collector, TimeSpan.FromMilliseconds(120));

        Assert.NotEmpty(samples);
        Assert.Contains(samples, s => s.Measurement == "system" && !s.Tags.ContainsKey("core") && s.Fields.ContainsKey("ram_total_bytes"));
        Assert.Contains(samples, s => s.Measurement == "system" && s.Tags.TryGetValue("core", out var core) && core == "0");
        Assert.Contains(samples, s => s.Measurement == "disk" && s.Tags["disk"] == "0 C:");
        Assert.Contains(samples, s => s.Measurement == "network" && s.Tags["interface"] == "Ethernet");
        Assert.All(samples, s => Assert.Equal("test-host", s.Tags["host"]));
    }

    [Fact]
    public async Task RunAsync_MemoryFailureIsIsolated_OtherDomainsKeepFlowing_AndRecoveryIsLogged()
    {
        var memoryCallCount = 0;
        var memory = new FakeMemoryUsageSource(() =>
        {
            memoryCallCount++;
            if (memoryCallCount <= 2)
            {
                throw new InvalidOperationException("simulated Win32 failure");
            }

            return new MemoryUsageSnapshot(100L, 40L, 60d, null, null, null);
        });

        var cpu = new FakeCpuUsageSource(() => new CpuUsageSnapshot(5d, Array.Empty<CpuCoreUsage>()));
        var disk = new FakeDiskUsageSource(() => Array.Empty<DiskUsageSnapshot>());
        var network = new FakeNetworkUsageSource(() => Array.Empty<NetworkUsageSnapshot>());

        var warnings = new List<string>();
        var infos = new List<string>();

        var collector = new SystemCollector(
            cpu, memory, disk, network,
            host: "test-host",
            interval: TickInterval,
            logWarning: warnings.Add,
            logInformation: infos.Add);

        var samples = await RunForAsync(collector, TimeSpan.FromMilliseconds(220));

        // While memory fails, the system sample must still carry cpu_usage_pct
        // without a zero-filled ram_total_bytes.
        Assert.Contains(samples, s =>
            s.Measurement == "system" &&
            s.Fields.ContainsKey("cpu_usage_pct") &&
            !s.Fields.ContainsKey("ram_total_bytes"));

        // Once memory recovers, ram_total_bytes reappears.
        Assert.Contains(samples, s => s.Measurement == "system" && s.Fields.ContainsKey("ram_total_bytes"));

        Assert.Contains(warnings, w => w.Contains("Memory metrics unavailable", StringComparison.Ordinal));
        Assert.Contains(infos, i => i.Contains("Memory metrics recovered", StringComparison.Ordinal));
    }

    [Fact]
    public void Dispose_DisposesAllUnderlyingSources()
    {
        var cpu = new FakeCpuUsageSource(() => new CpuUsageSnapshot(null, Array.Empty<CpuCoreUsage>()));
        var memory = new FakeMemoryUsageSource(() => new MemoryUsageSnapshot(null, null, null, null, null, null));
        var disk = new FakeDiskUsageSource(() => Array.Empty<DiskUsageSnapshot>());
        var network = new FakeNetworkUsageSource(() => Array.Empty<NetworkUsageSnapshot>());

        var collector = new SystemCollector(cpu, memory, disk, network);
        collector.Dispose();

        Assert.True(cpu.Disposed);
        Assert.True(memory.Disposed);
        Assert.True(disk.Disposed);
        Assert.True(network.Disposed);
    }

    private static async Task<List<MetricSample>> RunForAsync(SystemCollector collector, TimeSpan duration)
    {
        var channel = Channel.CreateUnbounded<MetricSample>();
        using var cts = new CancellationTokenSource();

        var runTask = collector.RunAsync(channel.Writer, cts.Token);
        await Task.Delay(duration);
        cts.Cancel();

        // A failing domain must never surface as an unhandled exception from
        // RunAsync; only cooperative cancellation may complete the loop.
        await runTask;

        channel.Writer.TryComplete();

        var samples = new List<MetricSample>();
        while (channel.Reader.TryRead(out var sample))
        {
            samples.Add(sample);
        }

        return samples;
    }
}
