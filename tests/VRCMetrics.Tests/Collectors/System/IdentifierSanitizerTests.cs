using VRCMetrics.Collectors.System.Utilities;
using Xunit;

namespace VRCMetrics.Tests.Collectors.System;

public sealed class IdentifierSanitizerTests
{
    [Fact]
    public void Sanitize_TrimsSurroundingWhitespace()
    {
        Assert.Equal("0 C:", IdentifierSanitizer.Sanitize("  0 C:  "));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Sanitize_FallsBackToUnknown_WhenMissingOrBlank(string? raw)
    {
        Assert.Equal("unknown", IdentifierSanitizer.Sanitize(raw));
    }

    [Fact]
    public void Sanitize_PreservesOrdinaryNames()
    {
        Assert.Equal("Realtek Gaming 2.5GbE Family Controller", IdentifierSanitizer.Sanitize("Realtek Gaming 2.5GbE Family Controller"));
    }
}
