using System.Threading.Channels;
using VRCMetrics.Models;

namespace VRCMetrics.Output;

/// <summary>
/// Writes each <see cref="MetricSample"/> as one human-readable line to
/// stderr. This exists purely so a developer running `dotnet run` locally
/// can observe collector behavior (values changing, WARN/recovered
/// transitions) while debugging.
///
/// This is NOT the production output path. Per docs/ARCHITECTURE.md
/// "Output boundary", stdout is reserved for Influx Line Protocol only,
/// and that formatter/sink does not exist yet.
/// </summary>
public sealed class DebugConsoleSink : IMetricSink
{
    public async Task RunAsync(ChannelReader<MetricSample> reader, CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var sample in reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
            {
                WriteSample(sample);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
    }

    private static void WriteSample(MetricSample sample)
    {
        var tags = string.Join(',', sample.Tags.Select(tag => $"{tag.Key}={tag.Value}"));
        var fields = string.Join(',', sample.Fields.Select(field => $"{field.Key}={field.Value}"));
        Console.Error.WriteLine($"{sample.Timestamp:O} {sample.Measurement}[{tags}] {fields}");
    }
}
