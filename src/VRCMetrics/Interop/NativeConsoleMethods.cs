using System.Runtime.InteropServices;

namespace VRCMetrics.Interop;

/// <summary>
/// Lets the WinExe build reuse an invoking console session for `--console`
/// mode, matching the standard hybrid GUI/CLI executable pattern.
/// Source: https://learn.microsoft.com/windows/console/attachconsole
/// </summary>
internal static class NativeConsoleMethods
{
    internal const int AttachParentProcess = -1;

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool AttachConsole(int dwProcessId);
}
