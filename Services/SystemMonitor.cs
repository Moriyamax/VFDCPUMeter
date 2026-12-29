using System;
using System.Runtime.InteropServices;
using VfdCpuMeter.Models;

namespace VfdCpuMeter.Services;

/// <summary>Reads overall CPU usage and physical memory usage using Win32 APIs only.</summary>
public sealed class SystemMonitor
{
    private const double BytesPerGb = 1024.0 * 1024.0 * 1024.0;

    private ulong _prevIdle;
    private ulong _prevKernel;
    private ulong _prevUser;
    private bool _hasCpuBaseline;

    public MeterSnapshot Sample()
    {
        var cpu = SampleCpu();
        var (ramPercent, usedGb, totalGb) = SampleMemory();
        return new MeterSnapshot(cpu, ramPercent, usedGb, totalGb);
    }

    private double SampleCpu()
    {
        if (!NativeMethods.GetSystemTimes(out var idle, out var kernel, out var user))
        {
            return 0.0;
        }

        var idleTicks = ToUInt64(idle);
        var kernelTicks = ToUInt64(kernel);
        var userTicks = ToUInt64(user);

        var total = kernelTicks + userTicks;
        double usage = 0.0;

        if (_hasCpuBaseline && total > _prevKernel + _prevUser)
        {
            var totalDelta = total - (_prevKernel + _prevUser);
            var idleDelta = idleTicks >= _prevIdle ? idleTicks - _prevIdle : 0;
            usage = (totalDelta - idleDelta) * 100.0 / totalDelta;
        }

        _prevIdle = idleTicks;
        _prevKernel = kernelTicks;
        _prevUser = userTicks;
        _hasCpuBaseline = true;

        return Math.Clamp(usage, 0.0, 100.0);
    }

    private static (double Percent, double UsedGb, double TotalGb) SampleMemory()
    {
        var status = new NativeMethods.MEMORYSTATUSEX
        {
            Length = (uint)Marshal.SizeOf<NativeMethods.MEMORYSTATUSEX>(),
        };

        if (!NativeMethods.GlobalMemoryStatusEx(ref status) || status.TotalPhys == 0)
        {
            return (0.0, 0.0, 0.0);
        }

        var usedBytes = status.TotalPhys > status.AvailPhys ? status.TotalPhys - status.AvailPhys : 0;
        var percent = usedBytes * 100.0 / status.TotalPhys;
        return (Math.Clamp(percent, 0.0, 100.0), usedBytes / BytesPerGb, status.TotalPhys / BytesPerGb);
    }

    private static ulong ToUInt64(NativeMethods.FILETIME value) =>
        ((ulong)value.HighDateTime << 32) | value.LowDateTime;
}
