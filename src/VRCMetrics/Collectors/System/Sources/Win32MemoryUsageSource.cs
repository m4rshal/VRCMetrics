using System.Management;
using System.Runtime.InteropServices;
using VRCMetrics.Collectors.System.Interop;
using VRCMetrics.Collectors.System.Utilities;

namespace VRCMetrics.Collectors.System.Sources;

/// <summary>
/// Reads RAM / commit from Win32 APIs and page file usage from WMI.
/// Sources:
/// https://learn.microsoft.com/windows/win32/api/sysinfoapi/nf-sysinfoapi-globalmemorystatusex
/// https://learn.microsoft.com/windows/win32/api/psapi/nf-psapi-getperformanceinfo
/// https://learn.microsoft.com/windows/win32/cimwin32prov/win32-pagefileusage
///
/// GetPerformanceInfo (not MEMORYSTATUSEX.ullTotalPageFile/ullAvailPageFile)
/// is used for commit, because Microsoft Learn documents the MEMORYSTATUSEX
/// values as "the current committed memory limit for the system OR THE
/// CURRENT PROCESS, WHICHEVER IS SMALLER" and explicitly recommends
/// GetPerformanceInfo for the exact system-wide value.
/// </summary>
public sealed class Win32MemoryUsageSource : IMemoryUsageSource
{
    public MemoryUsageSnapshot Read()
    {
        long? ramTotal = null;
        long? ramAvailable = null;
        double? ramUsagePct = null;
        long? commitUsed = null;
        long? commitLimit = null;

        var status = new NativeMemoryMethods.MEMORYSTATUSEX
        {
            dwLength = (uint)Marshal.SizeOf<NativeMemoryMethods.MEMORYSTATUSEX>()
        };

        if (NativeMemoryMethods.GlobalMemoryStatusEx(ref status))
        {
            ramTotal = (long)status.ullTotalPhys;
            ramAvailable = (long)status.ullAvailPhys;
            ramUsagePct = status.dwMemoryLoad;
        }

        var performanceInfo = new NativeMemoryMethods.PERFORMANCE_INFORMATION
        {
            cb = (uint)Marshal.SizeOf<NativeMemoryMethods.PERFORMANCE_INFORMATION>()
        };

        if (NativeMemoryMethods.GetPerformanceInfo(ref performanceInfo, performanceInfo.cb))
        {
            commitUsed = UnitConversion.PagesToBytes(performanceInfo.CommitTotal, performanceInfo.PageSize);
            commitLimit = UnitConversion.PagesToBytes(performanceInfo.CommitLimit, performanceInfo.PageSize);
        }

        var pagefileUsed = TryReadPagefileUsedBytes();

        return new MemoryUsageSnapshot(ramTotal, ramAvailable, ramUsagePct, commitUsed, commitLimit, pagefileUsed);
    }

    private static long? TryReadPagefileUsedBytes()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT CurrentUsage FROM Win32_PageFileUsage");
            using var results = searcher.Get();

            long totalMegabytes = 0;
            var found = false;
            foreach (ManagementBaseObject result in results)
            {
                using (result)
                {
                    totalMegabytes += Convert.ToInt64(result["CurrentUsage"]);
                    found = true;
                }
            }

            // A system genuinely without a page file has zero usage; that is
            // a real value, not a missing one.
            return UnitConversion.MegabytesToBytes(found ? totalMegabytes : 0L);
        }
        catch (ManagementException)
        {
            return null;
        }
        catch (COMException)
        {
            return null;
        }
    }
}
