using System;
using System.Runtime.InteropServices;

namespace DIYLevelFastInit
{
    /// <summary>Sample physical headroom in the x64 process, before admitting more files.</summary>
    internal static class MemoryBudget
    {
        private const long MiB = 1048576L;
        internal const long Ceiling = 16384 * MiB;

        [StructLayout(LayoutKind.Sequential)]
        private struct MemoryStatus
        {
            internal uint Length, Load;
            internal ulong TotalPhysical, AvailablePhysical, TotalPageFile, AvailablePageFile;
            internal ulong TotalVirtual, AvailableVirtual, AvailableExtendedVirtual;
        }

        [DllImport("kernel32.dll")]
        private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);

        internal static long Read()
        {
            var status = new MemoryStatus { Length = (uint)Marshal.SizeOf(typeof(MemoryStatus)) };
            return Calculate(GlobalMemoryStatusEx(ref status) ? (long)status.AvailablePhysical : -1);
        }

        internal static long Calculate(long availableBytes)
        {
            if (availableBytes < 0) return 800 * MiB;
            long free = availableBytes / MiB;
            long target = Math.Min(free / 2, free - 2048);
            return Math.Min(Ceiling, Math.Max(128, target) * MiB);
        }
    }
}
