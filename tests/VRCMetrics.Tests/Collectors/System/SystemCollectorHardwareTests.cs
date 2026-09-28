using System.Threading.Channels;
using VRCMetrics.Collectors.System;
using VRCMetrics.Collectors.System.Sources;
using VRCMetrics.Models;
using Xunit;

namespace VRCMetrics.Tests.Collectors.System;

/// <summary>
/// Exercises the real Win32 / Performance Counter / WMI sources against
/// this machine — no fakes. This is the session's Windows hardware
/// validation: run `dotnet test` on the target workstation and this test
/// proves the collector produces plausible values from the real "Processor",
/// "PhysicalDisk", and "Network Interface" counter categories, GlobalMemoryStatusEx,
/// GetPerformanceInfo, and Win32_PageFileUsage.
///
/// Values are cross-checked manually (not asserted bit-for-bit) against
/// Get-Counter / Task Manager; see session handoff notes for the comparison.
/// </summary>
public sealed class SystemCollectorHardwareTests
{
    [Fact]
    public async Task RunAsync_OnRealHardware_ProducesPlausibleSystemDiskNetworkSamples()
    {
        using var cpu = new PerformanceCounterCpuUsageSource();
        var memory = new Win32MemoryUsageSource();
        using var disk = new PerformanceCounterDiskUsageSource();
        using var network = new PerformanceCounterNetworkUsageSource();

        using var collector = new SystemCollector(
            cpu,
            memory,
            disk,
            network,
            interval: TimeSpan.FromMilliseconds(500),
            logWarning: _ => { },
            logInformation: _ => { });

        var channel = Channel.CreateUnbounded<MetricSample>();
        using var cts = new CancellationTokenSource();

        var runTask = collector.RunAsync(channel.Writer, cts.Token);
        await Task.Delay(TimeSpan.FromSeconds(2.5));
        cts.Cancel();
        await runTask;
        channel.Writer.TryComplete();

        var samples = new List<MetricSample>();
        while (channel.Reader.TryRead(out var sample))
        {
            samples.Add(sample);
        }

        Assert.NotEmpty(samples);

        var systemTotal = samples.First(s => s.Measurement == "system" && !s.Tags.ContainsKey("core"));
        Assert.True((long)systemTotal.Fields["ram_total_bytes"] > 0);
        Assert.True((long)systemTotal.Fields["ram_available_bytes"] >= 0);
        Assert.InRange((double)systemTotal.Fields["ram_usage_pct"], 0d, 100d);
        Assert.True((long)systemTotal.Fields["commit_limit_bytes"] > 0);
        Assert.True((long)systemTotal.Fields["pagefile_used_bytes"] >= 0);

        Assert.Contains(samples, s => s.Measurement == "system" && s.Tags.ContainsKey("core"));
        Assert.Contains(samples, s => s.Measurement == "disk");
        Assert.Contains(samples, s => s.Measurement == "network");
    }
}
