using System.Runtime.InteropServices;
using Windows.UI.ViewManagement;

namespace VRCMetrics.Gui.Theming;

/// <summary>
/// Reads the current Windows accent color via the documented WinRT
/// UISettings projection.
/// Source: https://learn.microsoft.com/uwp/api/windows.ui.viewmanagement.uisettings.getcolorvalue
/// </summary>
internal static class AccentColor
{
    private static readonly Color Fallback = Color.FromArgb(0x00, 0x78, 0xD4); // Windows default accent blue
    private static readonly UISettings UiSettings = new();

    internal static Color GetAccentColor()
    {
        try
        {
            var accent = UiSettings.GetColorValue(UIColorType.Accent);
            return Color.FromArgb(accent.A, accent.R, accent.G, accent.B);
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException)
        {
            return Fallback;
        }
    }
}
