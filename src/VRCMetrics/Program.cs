using VRCMetrics.Collectors;
using VRCMetrics.Collectors.System;
using VRCMetrics.Collectors.System.Sources;
using VRCMetrics.Gui;
using VRCMetrics.Interop;
using VRCMetrics.Output;
using VRCMetrics.Services;

namespace VRCMetrics;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        if (args.Contains("--console"))
        {
            RunConsoleAsync().GetAwaiter().GetResult();
            return;
        }

        RunGui();
    }

    private static void RunGui()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext());
    }

    private static async Task RunConsoleAsync()
    {
        // WinExe apps have no console attached unless one is already
        // provided (e.g. redirected/PTY). Reuse an interactive invoking
        // shell's console when present; ignored if one is already attached.
        NativeConsoleMethods.AttachConsole(NativeConsoleMethods.AttachParentProcess);

        using var cancellation = new CancellationTokenSource();

        Console.CancelKeyPress += (_, cancelArgs) =>
        {
            cancelArgs.Cancel = true;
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

        Console.Error.WriteLine("VRCMetrics started (console mode). DebugConsoleSink is active (stderr) - not the production Telegraf/stdout pipeline.");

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
