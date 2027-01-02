using System;
using System.Runtime.InteropServices;

namespace DIYLevelFastInit
{
    /// <summary>Sample physical headroom in the x64 process, before admitting more files.</summary>
    internal static class MemoryBudget
    {
        private const long MiB = 1048576L;
        internal const long FixedCeiling = 16384 * MiB;

        [StructLayout(LayoutKind.Sequential)]
        private struct MemoryStatus
        {
            internal uint Length, Load;
            internal ulong TotalPhysical, AvailablePhysical, TotalPageFile, AvailablePageFile;
            internal ulong TotalVirtual, AvailableVirtual, AvailableExtendedVirtual;
        }

        [DllImport("kernel32.dll")]
        private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);

        internal static Func<long, long> CreateSampler()
        {
            long baseline = Environment.WorkingSet;
            return reserved =>
            {
                var status = new MemoryStatus { Length = (uint)Marshal.SizeOf(typeof(MemoryStatus)) };
                if (!GlobalMemoryStatusEx(ref status)) return Calculate(-1);
                return Calculate((long)status.AvailablePhysical, reserved, Environment.WorkingSet - baseline);
            };
        }

        internal static long Calculate(long availableBytes, long reserved = 0, long residentGrowth = 0)
        {
            if (availableBytes < 0) return 800 * MiB;
            // The OS has already subtracted resident pages from available memory.
            long resident = Math.Min(reserved, Math.Max(0, residentGrowth));
            return resident + Math.Max(128 * MiB, availableBytes / 10 * 9);
        }
    }
}
