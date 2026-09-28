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

        Console.Error.WriteLine("VRCMetrics scaffold started. No collectors are enabled yet.");

        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellation.Token);
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown.
        }
    }
}
