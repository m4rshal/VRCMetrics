using System.Runtime.InteropServices;

namespace VRCMetrics.Gui.Theming;

/// <summary>
/// Applies the documented "Explorer" visual style to list-like controls for
/// modern hover/selection rendering.
/// Source: https://learn.microsoft.com/windows/win32/api/uxtheme/nf-uxtheme-setwindowtheme
/// </summary>
internal static class NativeVisualStyles
{
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string? pszSubIdList);

    internal static void ApplyExplorerTheme(Control control)
    {
        if (control.IsHandleCreated)
        {
            SetWindowTheme(control.Handle, "Explorer", null);
        }
        else
        {
            control.HandleCreated += (_, _) => SetWindowTheme(control.Handle, "Explorer", null);
        }
    }
}
