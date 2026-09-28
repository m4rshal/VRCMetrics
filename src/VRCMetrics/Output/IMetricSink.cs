using System.Threading.Channels;
using VRCMetrics.Models;

namespace VRCMetrics.Output;

public interface IMetricSink
{
    Task RunAsync(
        ChannelReader<MetricSample> reader,
        CancellationToken cancellationToken);
}
