using VRCMetrics.Collectors.System.Utilities;
using Xunit;

namespace VRCMetrics.Tests.Collectors.System;

public sealed class UnitConversionTests
{
    [Theory]
    [InlineData(0d, 0d)]
    [InlineData(1d, 1000d)]
    [InlineData(0.0125d, 12.5d)]
    public void SecondsToMilliseconds_ConvertsExactly(double seconds, double expectedMs)
    {
        Assert.Equal(expectedMs, UnitConversion.SecondsToMilliseconds(seconds), precision: 10);
    }

    [Fact]
    public void MegabytesToBytes_UsesBinaryMegabyte()
    {
        Assert.Equal(1024L * 1024L, UnitConversion.MegabytesToBytes(1));
        Assert.Equal(0L, UnitConversion.MegabytesToBytes(0));
    }

    [Fact]
    public void PagesToBytes_MultipliesPagesByPageSize()
    {
        Assert.Equal(40_960L, UnitConversion.PagesToBytes(pages: 10, pageSize: 4096));
        Assert.Equal(0L, UnitConversion.PagesToBytes(pages: 0, pageSize: 4096));
    }
}
