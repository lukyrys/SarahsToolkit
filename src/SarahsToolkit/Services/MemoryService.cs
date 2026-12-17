using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace SarahsToolkit.Services
{
    public class MemoryService
    {
        private const int SystemMemoryListInformation = 80;

        private enum MemoryListCommand : int
        {
            MemoryCaptureAccessedBits = 0,
            MemoryCaptureAndResetAccessedBits = 1,
            MemoryEmptyWorkingSets = 2,
            MemoryFlushModifiedList = 3,
            MemoryPurgeStandbyList = 4,
            MemoryPurgeLowPriorityStandbyList = 5,
        }

        [DllImport("ntdll.dll")]
        private static extern int NtSetSystemInformation(
            int SystemInformationClass,
            ref int SystemInformation,
            int SystemInformationLength);

        [DllImport("ntdll.dll")]
        private static extern int RtlAdjustPrivilege(
            int Privilege,
            [MarshalAs(UnmanagedType.Bool)] bool Enable,
            [MarshalAs(UnmanagedType.Bool)] bool CurrentThread,
            out bool Enabled);

        private const int SeProfileSingleProcessPrivilege = 13;

        [StructLayout(LayoutKind.Sequential)]
        private struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool EmptyWorkingSet(IntPtr hProcess);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        private static int RunMemoryListCommand(int command)
        {
            return NtSetSystemInformation(SystemMemoryListInformation,
                ref command, sizeof(int));
        }

        private static readonly HashSet<string> ProtectedProcessNames =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "system", "idle", "registry", "memory compression",
                "smss", "csrss", "wininit", "winlogon", "lsass",
                "services", "svchost", "dwm", "fontdrvhost",
            };

        public static bool TryFreeMemoryDeep(out string error, out int trimmedCount)
        {
            error = "";
            trimmedCount = 0;
            bool anySucceeded = false;
            try
            {
                RtlAdjustPrivilege(SeProfileSingleProcessPrivilege, true, false, out _);
                int ownId = Process.GetCurrentProcess().Id;

                foreach (Process proc in Process.GetProcesses())
                {
                    try
                    {
                        if (proc.Id == ownId || proc.Id <= 4 || proc.HasExited)
                            continue;
                        string name = "";
                        try { name = proc.ProcessName; } catch { continue; }
                        if (ProtectedProcessNames.Contains(name))
                            continue;
                        if (EmptyWorkingSet(proc.Handle))
                        {
                            trimmedCount++;
                            anySucceeded = true;
                        }
                    }
                    catch { }
                    finally { try { proc.Dispose(); } catch { } }
                }

                int flushStatus = RunMemoryListCommand((int)MemoryListCommand.MemoryFlushModifiedList);
                if (flushStatus == 0)
                    anySucceeded = true;

                int purgeStatus = RunMemoryListCommand((int)MemoryListCommand.MemoryPurgeStandbyList);
                if (purgeStatus == 0)
                    anySucceeded = true;
                else if (!anySucceeded)
                    error = "Windows refused the memory clean (status 0x" + purgeStatus.ToString("X8") + ").";

                return anySucceeded;
            }
            catch (Exception ex)
            {
                if (!anySucceeded)
                    error = ex.Message;
                return anySucceeded;
            }
        }

        public static ulong GetAvailableBytes()
        {
            var st = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
            return GlobalMemoryStatusEx(ref st) ? st.ullAvailPhys : 0;
        }

        public static string FormatGb(ulong bytes)
        {
            return (bytes / 1073741824.0).ToString("0.0") + " GB";
        }

        public static bool TryPurgeStandbyList(out string error)
        {
            error = "";
            try
            {
                RtlAdjustPrivilege(SeProfileSingleProcessPrivilege, true, false, out _);
                int command = (int)MemoryListCommand.MemoryPurgeStandbyList;
                int status = NtSetSystemInformation(SystemMemoryListInformation,
                    ref command, sizeof(int));
                if (status != 0)
                {
                    error = "Windows refused the purge (status 0x" + status.ToString("X8") + ").";
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }
}
