using System.Diagnostics;
using VRCMetrics.Collectors.System.Utilities;

namespace VRCMetrics.Collectors.System.Sources;

/// <summary>
/// Reads CPU usage from the "Processor" Performance Counter category
/// (% Processor Time). One counter per logical processor plus "_Total".
/// Source: https://learn.microsoft.com/windows/win32/wmisdk/processor-object
/// </summary>
public sealed class PerformanceCounterCpuUsageSource : ICpuUsageSource, IDisposable
{
    private const string Category = "Processor";
    private const string CounterName = "% Processor Time";
    private const string TotalInstance = "_Total";

    private readonly PerformanceCounter _total;
    private readonly IReadOnlyList<(string Core, PerformanceCounter Counter)> _cores;

    public PerformanceCounterCpuUsageSource()
    {
        _total = new PerformanceCounter(Category, CounterName, TotalInstance, readOnly: true);
        Prime(_total);

        var cores = new List<(string, PerformanceCounter)>();
        foreach (var instance in new PerformanceCounterCategory(Category).GetInstanceNames()
                     .Where(name => !string.Equals(name, TotalInstance, StringComparison.Ordinal))
                     .OrderBy(ParseCoreIndex))
        {
            var counter = new PerformanceCounter(Category, CounterName, instance, readOnly: true);
            Prime(counter);
            cores.Add((instance, counter));
        }

        _cores = cores;
    }

    public CpuUsageSnapshot Read()
    {
        var total = TryReadPercentage(_total);
        var cores = new List<CpuCoreUsage>(_cores.Count);
        foreach (var (core, counter) in _cores)
        {
            cores.Add(new CpuCoreUsage(core, TryReadPercentage(counter)));
        }

        return new CpuUsageSnapshot(total, cores);
    }

    public void Dispose()
    {
        _total.Dispose();
        foreach (var (_, counter) in _cores)
        {
            counter.Dispose();
        }
    }

    private static void Prime(PerformanceCounter counter)
    {
        // The first NextValue() call after construction only establishes the
        // PDH rate-counter baseline; its return value is meaningless.
        try
        {
            counter.NextValue();
        }
        catch (InvalidOperationException)
        {
            // Unavailable at construction time; Read() keeps retrying per tick.
        }
    }

    private static double? TryReadPercentage(PerformanceCounter counter)
    {
        try
        {
            return PercentageMath.ClampToPercentageRange(counter.NextValue());
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private static int ParseCoreIndex(string instanceName)
        => int.TryParse(instanceName, out var index) ? index : int.MaxValue;
}
