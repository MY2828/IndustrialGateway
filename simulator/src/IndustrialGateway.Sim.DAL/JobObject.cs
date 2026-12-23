using System;
using System.Runtime.InteropServices;

namespace IndustrialGateway.Sim.DAL
{
    /// <summary>
    /// Windows Job Object 封装：用来给"模拟容器"里的子进程设置内存上限并读取内存峰值。
    /// 对应 Linux 容器里的 Cgroups（--memory 参数），这就是 Docker 资源隔离在本机的等价实现。
    /// </summary>
    public sealed class JobObject : IDisposable
    {
        private const uint JOB_OBJECT_LIMIT_PROCESS_MEMORY = 0x00000100;
        private const int JobObjectBasicAccountingInformation = 1;
        private const int JobObjectExtendedLimitInformation = 9;

        [StructLayout(LayoutKind.Sequential)]
        private struct JOBOBJECT_BASIC_LIMIT_INFORMATION
        {
            public long PerProcessUserTimeLimit;
            public long PerJobUserTimeLimit;
            public uint LimitFlags;
            public UIntPtr MinimumWorkingSetSize;
            public UIntPtr MaximumWorkingSetSize;
            public uint ActiveProcessLimit;
            public UIntPtr Affinity;
            public uint PriorityClass;
            public uint SchedulingClass;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct IO_COUNTERS
        {
            public ulong ReadOperationCount;
            public ulong WriteOperationCount;
            public ulong OtherOperationCount;
            public ulong ReadTransferCount;
            public ulong WriteTransferCount;
            public ulong OtherTransferCount;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
        {
            public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
            public IO_COUNTERS IoInfo;
            public UIntPtr ProcessMemoryLimit;
            public UIntPtr JobMemoryLimit;
            public UIntPtr PeakProcessMemoryUsed;
            public UIntPtr PeakJobMemoryUsed;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct JOBOBJECT_BASIC_ACCOUNTING_INFORMATION
        {
            public long TotalUserTime;
            public long TotalKernelTime;
            public long ThisPeriodTotalUserTime;
            public long ThisPeriodTotalKernelTime;
            public uint TotalPageFaultCount;
            public uint TotalProcesses;
            public uint ActiveProcesses;
            public uint TotalTerminatedProcesses;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateJobObject(IntPtr lpJobAttributes, string lpName);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetInformationJobObject(IntPtr hJob, int infoClass, ref JOBOBJECT_EXTENDED_LIMIT_INFORMATION lpJobObjectInfo, uint cbJobObjectInfoLength);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool QueryInformationJobObject(IntPtr hJob, int infoClass, out JOBOBJECT_BASIC_ACCOUNTING_INFORMATION lpJobObjectInfo, uint cbJobObjectInfoLength, IntPtr lpReturnLength);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AssignProcessToJobObject(IntPtr hJob, IntPtr hProcess);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        private IntPtr _handle;
        private bool _disposed;

        public bool IsValid { get { return _handle != IntPtr.Zero; } }
        public string LastError { get; private set; }

        public JobObject(long memoryLimitBytes)
        {
            _handle = CreateJobObject(IntPtr.Zero, null);
            if (_handle == IntPtr.Zero)
            {
                LastError = new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()).Message;
                return;
            }

            if (memoryLimitBytes > 0)
            {
                var info = new JOBOBJECT_EXTENDED_LIMIT_INFORMATION();
                info.BasicLimitInformation.LimitFlags = JOB_OBJECT_LIMIT_PROCESS_MEMORY;
                info.ProcessMemoryLimit = new UIntPtr((ulong)memoryLimitBytes);
                bool ok = SetInformationJobObject(
                    _handle,
                    JobObjectExtendedLimitInformation,
                    ref info,
                    (uint)Marshal.SizeOf(typeof(JOBOBJECT_EXTENDED_LIMIT_INFORMATION)));
                if (!ok)
                    LastError = new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()).Message;
            }
        }

        public bool Attach(System.Diagnostics.Process process)
        {
            if (!IsValid || process == null || process.HasExited) return false;
            bool ok = AssignProcessToJobObject(_handle, process.Handle);
            if (!ok)
                LastError = new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()).Message;
            return ok;
        }

        /// <summary>返回进程组内存峰值（字节），类似 docker stats 的 MEM USAGE / LIMIT。</summary>
        public long GetPeakMemoryBytes()
        {
            if (!IsValid) return 0;
            JOBOBJECT_BASIC_ACCOUNTING_INFORMATION accounting;
            bool ok = QueryInformationJobObject(
                _handle,
                JobObjectBasicAccountingInformation,
                out accounting,
                (uint)Marshal.SizeOf(typeof(JOBOBJECT_BASIC_ACCOUNTING_INFORMATION)),
                IntPtr.Zero);
            if (!ok) return 0;
            return QueryPeak();
        }

        private long QueryPeak()
        {
            // BasicAccountingInformation 不包含峰值内存，改为从 ExtendedLimitInformation 读取。
            IntPtr buf = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(JOBOBJECT_EXTENDED_LIMIT_INFORMATION)));
            try
            {
                int size;
                if (QueryExtended(_handle, JobObjectExtendedLimitInformation, buf, (uint)Marshal.SizeOf(typeof(JOBOBJECT_EXTENDED_LIMIT_INFORMATION)), out size))
                {
                    var extended = (JOBOBJECT_EXTENDED_LIMIT_INFORMATION)Marshal.PtrToStructure(buf, typeof(JOBOBJECT_EXTENDED_LIMIT_INFORMATION));
                    return (long)extended.PeakProcessMemoryUsed.ToUInt64();
                }
                return 0;
            }
            finally
            {
                Marshal.FreeHGlobal(buf);
            }
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool QueryInformationJobObject(IntPtr hJob, int infoClass, IntPtr lpJobObjectInfo, uint cbJobObjectInfoLength, out int lpReturnLength);

        private static bool QueryExtended(IntPtr hJob, int infoClass, IntPtr buf, uint size, out int returned)
        {
            return QueryInformationJobObject(hJob, infoClass, buf, size, out returned);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_handle != IntPtr.Zero)
            {
                CloseHandle(_handle);
                _handle = IntPtr.Zero;
            }
        }
    }
}
