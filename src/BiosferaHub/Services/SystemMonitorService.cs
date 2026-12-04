using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using BiosferaHub.Models;

namespace BiosferaHub.Services;

public sealed class SystemMonitorService
{
    private readonly object _cpuGate = new();
    private ulong? _previousIdle;
    private ulong? _previousTotal;
    private (ulong Idle, ulong Total)? _previousLinux;

    public Task<SystemSnapshot> ReadSnapshotAsync(CancellationToken cancellationToken = default)
        => Task.Run(ReadSnapshot, cancellationToken);

    private SystemSnapshot ReadSnapshot()
    {
        double? cpu = null;
        double? memory = null;
        ulong? used = null;
        ulong? total = null;

        if (OperatingSystem.IsWindows())
        {
            (cpu, used, total) = ReadWindowsMetrics();
        }
        else if (OperatingSystem.IsLinux())
        {
            (cpu, used, total) = ReadLinuxMetrics();
        }

        if (total is > 0 && used.HasValue)
            memory = Math.Clamp(used.Value * 100d / total.Value, 0d, 100d);

        var drive = ReadSystemDrive();
        return new SystemSnapshot(
            cpu,
            memory,
            used,
            total,
            drive?.Name,
            drive is null ? null : (ulong)drive.AvailableFreeSpace,
            drive is null ? null : (ulong)drive.TotalSize,
            RuntimeInformation.OSDescription,
            Environment.ProcessorCount,
            DateTimeOffset.Now);
    }

    private (double? Cpu, ulong? Used, ulong? Total) ReadWindowsMetrics()
    {
        if (!GetSystemTimes(out var idle, out var kernel, out var user))
            return (null, null, null);

        var idleValue = ToUInt64(idle);
        var totalValue = ToUInt64(kernel) + ToUInt64(user);
        double? cpu = null;
        lock (_cpuGate)
        {
            if (_previousIdle.HasValue && _previousTotal.HasValue)
            {
                var idleDelta = idleValue - _previousIdle.Value;
                var totalDelta = totalValue - _previousTotal.Value;
                if (totalDelta > 0 && idleDelta <= totalDelta)
                    cpu = Math.Clamp((totalDelta - idleDelta) * 100d / totalDelta, 0d, 100d);
            }
            _previousIdle = idleValue;
            _previousTotal = totalValue;
        }

        var state = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
        if (!GlobalMemoryStatusEx(ref state))
            return (cpu, null, null);

        return (cpu, state.TotalPhysical - state.AvailablePhysical, state.TotalPhysical);
    }

    private (double? Cpu, ulong? Used, ulong? Total) ReadLinuxMetrics()
    {
        double? cpu = null;
        try
        {
            var first = File.ReadLines("/proc/stat").FirstOrDefault();
            if (first is not null)
            {
                var values = first.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Skip(1)
                    .Select(value => ulong.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0UL)
                    .ToArray();
                if (values.Length >= 4)
                {
                    var idle = values[3] + (values.Length > 4 ? values[4] : 0UL);
                    var totalTicks = values.Aggregate(0UL, (sum, value) => sum + value);
                    lock (_cpuGate)
                    {
                        if (_previousLinux is { } previous)
                        {
                            var totalDelta = totalTicks - previous.Total;
                            var idleDelta = idle - previous.Idle;
                            if (totalDelta > 0 && idleDelta <= totalDelta)
                                cpu = Math.Clamp((totalDelta - idleDelta) * 100d / totalDelta, 0d, 100d);
                        }
                        _previousLinux = (idle, totalTicks);
                    }
                }
            }

            ulong? memoryTotal = null;
            ulong? memoryAvailable = null;
            foreach (var line in File.ReadLines("/proc/meminfo"))
            {
                var parts = line.Split(':', 2);
                if (parts.Length != 2)
                    continue;
                var number = parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
                if (!ulong.TryParse(number, NumberStyles.Integer, CultureInfo.InvariantCulture, out var kilobytes))
                    continue;
                if (parts[0] == "MemTotal") memoryTotal = kilobytes * 1024;
                if (parts[0] == "MemAvailable") memoryAvailable = kilobytes * 1024;
            }
            if (memoryTotal.HasValue && memoryAvailable.HasValue && memoryAvailable <= memoryTotal)
                return (cpu, memoryTotal.Value - memoryAvailable.Value, memoryTotal.Value);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return (cpu, null, null);
    }

    private static DriveInfo? ReadSystemDrive()
    {
        try
        {
            var root = Path.GetPathRoot(Environment.SystemDirectory);
            return DriveInfo.GetDrives().FirstOrDefault(drive =>
                drive.IsReady && (string.IsNullOrEmpty(root) || string.Equals(drive.RootDirectory.FullName, root, StringComparison.OrdinalIgnoreCase)));
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    private static ulong ToUInt64(System.Runtime.InteropServices.ComTypes.FILETIME value)
        => ((ulong)(uint)value.dwHighDateTime << 32) | (uint)value.dwLowDateTime;

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(out System.Runtime.InteropServices.ComTypes.FILETIME idleTime,
        out System.Runtime.InteropServices.ComTypes.FILETIME kernelTime,
        out System.Runtime.InteropServices.ComTypes.FILETIME userTime);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }
}
