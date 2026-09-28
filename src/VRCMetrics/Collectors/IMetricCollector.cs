using System.Threading.Channels;
using VRCMetrics.Models;

namespace VRCMetrics.Collectors;

public interface IMetricCollector
{
    string Name { get; }

    Task RunAsync(
        ChannelWriter<MetricSample> writer,
        CancellationToken cancellationToken);
}
