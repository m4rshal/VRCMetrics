using System.Threading.Channels;
using VRCMetrics.Models;

namespace VRCMetrics.Collectors.System;

/// <summary>
/// Collects Windows system metrics (CPU, RAM/commit/page file, disk,
/// network) once per <paramref name="interval"/> and writes them as
/// <see cref="MetricSample"/> to the shared channel.
///
/// Each metric domain (CPU / memory / disk / network) is read in isolation:
/// a failure in one domain omits that domain's fields/samples for the tick
/// (never zero-filled) without affecting the others or stopping the
/// collector. Only cooperative cancellation exits <see cref="RunAsync"/>.
/// </summary>
public sealed class SystemCollector : IMetricCollector, IDisposable
{
    public string Name => "system";

    private readonly ICpuUsageSource _cpuSource;
    private readonly IMemoryUsageSource _memorySource;
    private readonly IDiskUsageSource _diskSource;
    private readonly INetworkUsageSource _networkSource;
    private readonly string _host;
    private readonly TimeSpan _interval;
    private readonly Action<string> _logWarning;
    private readonly Action<string> _logInformation;

    private bool _cpuAvailable = true;
    private bool _memoryAvailable = true;
    private bool _diskAvailable = true;
    private bool _networkAvailable = true;

    public SystemCollector(
        ICpuUsageSource cpuSource,
        IMemoryUsageSource memorySource,
        IDiskUsageSource diskSource,
        INetworkUsageSource networkSource,
        string? host = null,
        TimeSpan? interval = null,
        Action<string>? logWarning = null,
        Action<string>? logInformation = null)
    {
        _cpuSource = cpuSource;
        _memorySource = memorySource;
        _diskSource = diskSource;
        _networkSource = networkSource;
        _host = host ?? Environment.MachineName;
        _interval = interval ?? TimeSpan.FromSeconds(1);
        _logWarning = logWarning ?? (message => Console.Error.WriteLine($"[system] WARN {message}"));
        _logInformation = logInformation ?? (message => Console.Error.WriteLine($"[system] {message}"));
    }

    public async Task RunAsync(ChannelWriter<MetricSample> writer, CancellationToken cancellationToken)
    {
        _logInformation("SystemCollector started");

        using var timer = new PeriodicTimer(_interval);

        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
            {
                var timestamp = DateTimeOffset.UtcNow;

                foreach (var sample in CollectTick(timestamp))
                {
                    await writer.WriteAsync(sample, cancellationToken).ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
        finally
        {
            _logInformation("SystemCollector stopped");
        }
    }

    private List<MetricSample> CollectTick(DateTimeOffset timestamp)
    {
        var samples = new List<MetricSample>();

        var memory = ReadDomain(
            _memorySource.Read,
            ref _memoryAvailable,
            "Memory metrics",
            static () => new MemoryUsageSnapshot(null, null, null, null, null, null));

        var cpu = ReadDomain(
            _cpuSource.Read,
            ref _cpuAvailable,
            "CPU metrics",
            static () => new CpuUsageSnapshot(null, Array.Empty<CpuCoreUsage>()));

        var systemSample = SystemMetricMapper.MapSystemTotal(memory, cpu.TotalUsagePct, _host, timestamp);
        if (systemSample is not null)
        {
            samples.Add(systemSample);
        }

        samples.AddRange(SystemMetricMapper.MapCpuCores(cpu.Cores, _host, timestamp));

        var disks = ReadDomain(
            _diskSource.Read,
            ref _diskAvailable,
            "Disk metrics",
            static () => Array.Empty<DiskUsageSnapshot>());
        samples.AddRange(SystemMetricMapper.MapDisks(disks, _host, timestamp));

        var networks = ReadDomain(
            _networkSource.Read,
            ref _networkAvailable,
            "Network metrics",
            static () => Array.Empty<NetworkUsageSnapshot>());
        samples.AddRange(SystemMetricMapper.MapNetworks(networks, _host, timestamp));

        return samples;
    }

    // Intentionally catches broadly: this is the designated fault-isolation
    // boundary between a single hardware-dependent domain (CPU/RAM/disk/
    // network) and the rest of the collector. Real sources can throw a wide
    // variety of exception types (Win32Exception, COMException,
    // ManagementException, InvalidOperationException, ...); any of them must
    // degrade that domain to "missing" for this tick rather than stop
    // sampling of the others or crash the process.
    private T ReadDomain<T>(Func<T> read, ref bool wasAvailable, string domainName, Func<T> fallback)
    {
        try
        {
            var value = read();
            if (!wasAvailable)
            {
                _logInformation($"{domainName} recovered");
                wasAvailable = true;
            }

            return value;
        }
        catch (Exception ex)
        {
            if (wasAvailable)
            {
                _logWarning($"{domainName} unavailable: {ex.Message}");
                wasAvailable = false;
            }

            return fallback();
        }
    }

    public void Dispose()
    {
        (_cpuSource as IDisposable)?.Dispose();
        (_memorySource as IDisposable)?.Dispose();
        (_diskSource as IDisposable)?.Dispose();
        (_networkSource as IDisposable)?.Dispose();
    }
}
