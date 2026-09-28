using System.Runtime.InteropServices;
using Windows.UI.ViewManagement;

namespace VRCMetrics.Gui.Theming;

/// <summary>
/// Reads the current system light/dark theme via the documented WinRT
/// UISettings projection (no registry reverse-engineering).
/// Source: https://learn.microsoft.com/uwp/api/windows.ui.viewmanagement.uisettings.getcolorvalue
/// </summary>
internal static class SystemTheme
{
    private static readonly UISettings UiSettings = new();

    internal static bool IsDarkThemeActive()
    {
        try
        {
            var background = UiSettings.GetColorValue(UIColorType.Background);
            var luminance = (0.299 * background.R) + (0.587 * background.G) + (0.114 * background.B);
            return luminance < 128;
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException)
        {
            return false;
        }
    }
}
