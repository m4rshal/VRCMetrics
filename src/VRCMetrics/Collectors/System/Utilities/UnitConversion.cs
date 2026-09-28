namespace VRCMetrics.Collectors.System.Utilities;

/// <summary>
/// Pure unit conversions between the native units returned by Windows APIs /
/// Performance Counters and the storage units defined in docs/METRICS.md
/// (bytes, milliseconds).
/// </summary>
public static class UnitConversion
{
    /// <summary>
    /// PhysicalDisk "Avg. Disk sec/Read" and "Avg. Disk sec/Write" counters
    /// report latency in seconds; the metrics schema stores latency in
    /// milliseconds.
    /// </summary>
    public static double SecondsToMilliseconds(double seconds) => seconds * 1000d;

    /// <summary>
    /// Win32_PageFileUsage.CurrentUsage is reported in megabytes.
    /// </summary>
    public static long MegabytesToBytes(long megabytes) => megabytes * 1024L * 1024L;

    /// <summary>
    /// PERFORMANCE_INFORMATION (GetPerformanceInfo) reports commit values as
    /// a page count; multiply by the reported page size to get bytes.
    /// </summary>
    public static long PagesToBytes(nuint pages, nuint pageSize) => (long)pages * (long)pageSize;
}
