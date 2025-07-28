using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace EInkDashboard.Monitoring.GameDataMonitoring
{
    internal static class ProcessPathUtil
    {
        [DllImport("kernel32.dll")]
        private static extern nint OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

        [DllImport("psapi.dll", CharSet = CharSet.Unicode)]
        private static extern uint GetModuleFileNameEx(nint hProcess, nint hModule, [Out] StringBuilder lpBaseName, [In][MarshalAs(UnmanagedType.U4)] int nSize);

        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(nint hObject);

        const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        const uint PROCESS_VM_READ = 0x0010;

        public static string? TryGetPath(int pid)
        {
            nint hProcess = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION | PROCESS_VM_READ, false, pid);
            if (hProcess == nint.Zero)
                return null;

            var buffer = new StringBuilder(1024);
            GetModuleFileNameEx(hProcess, nint.Zero, buffer, buffer.Capacity);
            CloseHandle(hProcess);

            return buffer.ToString();
        }

        public static string? GetProcessDescription(string path)
        {
            if (!File.Exists(path)) return null;

            FileVersionInfo versionInfo = FileVersionInfo.GetVersionInfo(path);
            return versionInfo.FileDescription;
        }
    }
}
