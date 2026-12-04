using System.Runtime.Versioning;

namespace BiosferaHub.Services;

public static class StartupManagerFactory
{
    public static IStartupManager Create(LocalAuditLog audit)
        => OperatingSystem.IsWindows() ? CreateWindows(audit) : new UnsupportedStartupManager();

    [SupportedOSPlatform("windows")]
    private static IStartupManager CreateWindows(LocalAuditLog audit) => new WindowsStartupManager(audit);
}
