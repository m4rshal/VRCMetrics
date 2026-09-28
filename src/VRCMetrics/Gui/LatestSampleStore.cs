using System.Collections.Concurrent;
using System.Threading.Channels;
using VRCMetrics.Models;
using VRCMetrics.Output;

namespace VRCMetrics.Gui;

/// <summary>
/// <see cref="IMetricSink"/> that keeps only the most recent
/// <see cref="MetricSample"/> per distinct (measurement, tag set) series, for
/// the GUI dashboard to poll. Does not touch stdout/stderr; this is a
/// separate consumption path from <see cref="DebugConsoleSink"/>.
/// </summary>
public sealed class LatestSampleStore : IMetricSink
{
    private readonly ConcurrentDictionary<string, MetricSample> _latest = new();

    public async Task RunAsync(ChannelReader<MetricSample> reader, CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var sample in reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
            {
                _latest[BuildSeriesKey(sample)] = sample;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
    }

    public IReadOnlyList<MetricSample> Snapshot() => _latest.Values.ToArray();

    public void Clear() => _latest.Clear();

    private static string BuildSeriesKey(MetricSample sample)
    {
        var sortedTags = sample.Tags.OrderBy(tag => tag.Key, StringComparer.Ordinal);
        var tagPart = string.Join(',', sortedTags.Select(tag => $"{tag.Key}={tag.Value}"));
        return $"{sample.Measurement}|{tagPart}";
    }
}
