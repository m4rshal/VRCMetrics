using VRCMetrics.Collectors.System.Utilities;
using Xunit;

namespace VRCMetrics.Tests.Collectors.System;

public sealed class MetricGuardsTests
{
    [Fact]
    public void NumericGuard_ClampNonNegative_GuardsOnlyLowerBound()
    {
        Assert.Equal(0d, NumericGuard.ClampNonNegative(-0.0001d));
        Assert.Equal(5d, NumericGuard.ClampNonNegative(5d));
        // "% Disk Time" is documented to legitimately exceed 100 on
        // multi-spindle volumes; the guard must not clamp the upper bound.
        Assert.Equal(340d, NumericGuard.ClampNonNegative(340d));
    }

    [Theory]
    [InlineData(-5d, 0d)]
    [InlineData(0d, 0d)]
    [InlineData(57.5d, 57.5d)]
    [InlineData(100d, 100d)]
    [InlineData(103.2d, 100d)]
    public void PercentageMath_ClampToPercentageRange_BoundsToZeroHundred(double input, double expected)
    {
        Assert.Equal(expected, PercentageMath.ClampToPercentageRange(input));
    }
}
