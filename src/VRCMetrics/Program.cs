using VRCMetrics.Collectors;
using VRCMetrics.Collectors.System;
using VRCMetrics.Collectors.System.Sources;
using VRCMetrics.Output;
using VRCMetrics.Services;

namespace VRCMetrics;

internal static class Program
{
    public static async Task Main()
    {
        using var cancellation = new CancellationTokenSource();

        Console.CancelKeyPress += (_, args) =>
        {
            args.Cancel = true;
            cancellation.Cancel();
        };

        var systemCollector = new SystemCollector(
            new PerformanceCounterCpuUsageSource(),
            new Win32MemoryUsageSource(),
            new PerformanceCounterDiskUsageSource(),
            new PerformanceCounterNetworkUsageSource());

        var host = new CollectorHost(
            collectors: [systemCollector],
            sink: new DebugConsoleSink());

        Console.Error.WriteLine("VRCMetrics started. DebugConsoleSink is active (stderr) - not the production Telegraf/stdout pipeline.");

        try
        {
            await host.RunAsync(cancellation.Token);
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown.
        }

        Console.Error.WriteLine("VRCMetrics stopped.");
    }
}
