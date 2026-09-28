using VRCMetrics.Gui;
using VRCMetrics.Gui.Telegraf;
using Xunit;

namespace VRCMetrics.Tests.Gui;

public sealed class TelegrafConfigGeneratorTests
{
    private static AppSettings MakeSettings(string url, string token, string org, string bucket) => new()
    {
        InfluxUrl = url,
        InfluxToken = token,
        InfluxOrg = org,
        InfluxBucket = bucket,
    };

    [Fact]
    public void Render_SubstitutesInfluxFields_AndLeavesNoPlaceholders()
    {
        var settings = MakeSettings("http://192.168.1.50:8086", "tok-123", "my-org", "my-bucket");

        var rendered = TelegrafConfigGenerator.Render(settings);

        Assert.Contains("urls = [\"http://192.168.1.50:8086\"]", rendered);
        Assert.Contains("token = \"tok-123\"", rendered);
        Assert.Contains("organization = \"my-org\"", rendered);
        Assert.Contains("bucket = \"my-bucket\"", rendered);
        Assert.DoesNotContain("${", rendered);
    }

    [Fact]
    public void Render_EscapesWindowsPathBackslashes_IntoValidTomlBasicString()
    {
        // Environment.ProcessPath on Windows is a backslash-separated path
        // (e.g. C:\Program Files\dotnet\testhost.exe); a naive substitution
        // into a TOML double-quoted string would corrupt escape sequences
        // such as \U or \P.
        var settings = MakeSettings("http://127.0.0.1:8086", string.Empty, string.Empty, "vrcmetrics");

        var rendered = TelegrafConfigGenerator.Render(settings);

        var expectedExePath = Environment.ProcessPath ?? "VRCMetrics.exe";
        var expectedEscaped = expectedExePath.Replace("\\", "\\\\");

        Assert.Contains($"command = [\"{expectedEscaped}\"]", rendered);
        AssertNoUnescapedBackslash(rendered);
    }

    [Fact]
    public void Render_EscapesQuotesAndBackslashesInUserSuppliedFields()
    {
        var settings = MakeSettings("http://127.0.0.1:8086", "weird\"token\\value", "org", "bucket");

        var rendered = TelegrafConfigGenerator.Render(settings);

        Assert.Contains("token = \"weird\\\"token\\\\value\"", rendered);
        AssertNoUnescapedBackslash(rendered);
    }

    private static void AssertNoUnescapedBackslash(string tomlText)
    {
        // Every backslash must introduce a valid TOML basic-string escape.
        // This test only needs to rule out the corruption case this bug
        // fix targets (e.g. \U from a Windows path), so it accepts the two
        // escapes these substitutions can produce: \\ and \".
        for (var i = 0; i < tomlText.Length; i++)
        {
            if (tomlText[i] != '\\')
            {
                continue;
            }

            Assert.True(
                i + 1 < tomlText.Length && (tomlText[i + 1] == '\\' || tomlText[i + 1] == '"'),
                $"Unescaped or invalid backslash escape at index {i}.");
            i++; // Skip the escaped pair.
        }
    }
}
