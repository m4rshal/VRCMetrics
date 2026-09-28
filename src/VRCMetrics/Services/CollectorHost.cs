using System.Threading.Channels;
using VRCMetrics.Collectors;
using VRCMetrics.Models;
using VRCMetrics.Output;

namespace VRCMetrics.Services;

public sealed class CollectorHost
{
    private readonly IReadOnlyList<IMetricCollector> _collectors;
    private readonly IMetricSink _sink;

    public CollectorHost(
        IEnumerable<IMetricCollector> collectors,
        IMetricSink sink)
    {
        _collectors = collectors.ToArray();
        _sink = sink;
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var channel = Channel.CreateUnbounded<MetricSample>(
            new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = false,
                AllowSynchronousContinuations = false
            });

        var sinkTask = _sink.RunAsync(channel.Reader, cancellationToken);
        var collectorTasks = _collectors
            .Select(collector => collector.RunAsync(channel.Writer, cancellationToken))
            .ToArray();

        try
        {
            await Task.WhenAll(collectorTasks);
        }
        finally
        {
            channel.Writer.TryComplete();

            foreach (var collector in _collectors)
            {
                if (collector is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }
        }

        await sinkTask;
    }
}
