namespace VRCMetrics.Collectors.System.Utilities;

/// <summary>
/// Normalizes raw Performance Counter instance names (disk, network
/// interface) into stable tag values. Windows disambiguates duplicate
/// instance names with surrounding whitespace variance across categories;
/// this only trims and substitutes a fallback for missing names. It does not
/// perform Influx Line Protocol escaping, which is the responsibility of the
/// output formatting layer.
/// </summary>
public static class IdentifierSanitizer
{
    private const string Fallback = "unknown";

    public static string Sanitize(string? raw) => string.IsNullOrWhiteSpace(raw) ? Fallback : raw.Trim();
}
