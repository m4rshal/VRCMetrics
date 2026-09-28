namespace VRCMetrics.Collectors.System.Utilities;

/// <summary>
/// Guards against floating point noise in PDH rate/timer counters (e.g. a
/// sample taken immediately after priming can yield a tiny negative value).
/// Does not clamp upper bounds: several Windows counters ("% Disk Time" on
/// multi-spindle volumes) are documented to legitimately exceed logical
/// limits, so callers decide whether an upper clamp applies.
/// </summary>
public static class NumericGuard
{
    public static double ClampNonNegative(double value, double min = 0d) => value < min ? min : value;
}

/// <summary>
/// Percentage values that the Windows APIs themselves define as bounded to
/// [0, 100] (CPU usage, MEMORYSTATUSEX.dwMemoryLoad). Not used for counters
/// that are documented to exceed 100 (see <see cref="NumericGuard"/>).
/// </summary>
public static class PercentageMath
{
    public static double ClampToPercentageRange(double value) => value switch
    {
        < 0d => 0d,
        > 100d => 100d,
        _ => value
    };
}
