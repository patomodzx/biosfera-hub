namespace BiosferaHub.Models;

public sealed record SystemSnapshot(
    double? CpuPercent,
    double? MemoryPercent,
    ulong? MemoryUsedBytes,
    ulong? MemoryTotalBytes,
    string? SystemDriveLabel,
    ulong? SystemDriveFreeBytes,
    ulong? SystemDriveTotalBytes,
    string OperatingSystem,
    int LogicalProcessors,
    DateTimeOffset SampledAt);
