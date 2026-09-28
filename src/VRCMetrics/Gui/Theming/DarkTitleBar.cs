using System.Runtime.InteropServices;

namespace VRCMetrics.Gui.Theming;

/// <summary>
/// Toggles the documented DWM immersive dark-mode title bar attribute so
/// top-level windows match the current system theme.
/// Source: https://learn.microsoft.com/windows/win32/api/dwmapi/ne-dwmapi-dwmwindowattribute
/// (DWMWA_USE_IMMERSIVE_DARK_MODE = 20, Windows 11 build 22000+).
/// This only affects the non-client title bar; it intentionally does not
/// attempt to re-theme individual controls (no supported API for that in
/// WinForms on .NET 8 without undocumented calls).
/// </summary>
internal static class DarkTitleBar
{
    private const int DwmwaUseImmersiveDarkMode = 20;

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int dwAttribute, ref int pvAttribute, int cbAttribute);

    internal static void Apply(Form form)
    {
        void ApplyToHandle()
        {
            var useDark = SystemTheme.IsDarkThemeActive() ? 1 : 0;
            try
            {
                DwmSetWindowAttribute(form.Handle, DwmwaUseImmersiveDarkMode, ref useDark, sizeof(int));
            }
            catch (DllNotFoundException)
            {
                // Older Windows without dwmapi support for this attribute; no-op.
            }
            catch (EntryPointNotFoundException)
            {
                // Windows build predates DWMWA_USE_IMMERSIVE_DARK_MODE; no-op.
            }
        }

        if (form.IsHandleCreated)
        {
            ApplyToHandle();
        }
        else
        {
            form.HandleCreated += (_, _) => ApplyToHandle();
        }
    }
}
