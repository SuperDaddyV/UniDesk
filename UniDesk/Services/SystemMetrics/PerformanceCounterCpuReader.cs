using System.Runtime.InteropServices;

namespace UniDesk.Services;

public sealed class PerformanceCounterCpuReader : IDisposable
{
    private readonly object _sync = new();
    private ulong _previousIdle;
    private ulong _previousKernel;
    private ulong _previousUser;
    private bool _hasBaseline;

    public PerformanceCounterCpuReader()
    {
        if (TryGetTimes(out var idle, out var kernel, out var user))
        {
            _previousIdle = idle;
            _previousKernel = kernel;
            _previousUser = user;
            _hasBaseline = true;
        }
    }

    public double? ReadUsage()
    {
        lock (_sync)
        {
            if (!TryGetTimes(out var idle, out var kernel, out var user))
            {
                return null;
            }

            if (!_hasBaseline)
            {
                _previousIdle = idle;
                _previousKernel = kernel;
                _previousUser = user;
                _hasBaseline = true;
                return null;
            }

            var idleDelta = idle >= _previousIdle ? idle - _previousIdle : 0UL;
            var kernelDelta = kernel >= _previousKernel ? kernel - _previousKernel : 0UL;
            var userDelta = user >= _previousUser ? user - _previousUser : 0UL;

            _previousIdle = idle;
            _previousKernel = kernel;
            _previousUser = user;

            var totalSystem = kernelDelta + userDelta;
            if (totalSystem == 0 || totalSystem < idleDelta)
            {
                return null;
            }

            var busy = totalSystem - idleDelta;
            return SensorSelection.NormalizePercentage(busy * 100.0 / totalSystem);
        }
    }

    public void Dispose()
    {
    }

    private static bool TryGetTimes(out ulong idle, out ulong kernel, out ulong user)
    {
        if (!GetSystemTimes(out var idleTime, out var kernelTime, out var userTime))
        {
            idle = 0;
            kernel = 0;
            user = 0;
            return false;
        }

        idle = ToUInt64(idleTime);
        kernel = ToUInt64(kernelTime);
        user = ToUInt64(userTime);
        return true;
    }

    private static ulong ToUInt64(FileTime ft) =>
        ((ulong)(uint)ft.dwHighDateTime << 32) | (uint)ft.dwLowDateTime;

    [StructLayout(LayoutKind.Sequential)]
    private struct FileTime
    {
        public int dwLowDateTime;
        public int dwHighDateTime;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(
        out FileTime lpIdleTime,
        out FileTime lpKernelTime,
        out FileTime lpUserTime);
}
