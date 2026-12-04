namespace BiosferaHub.Services;

public static class AppStoragePaths
{
    public static string Root { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "BiosferaHub");

    public static string StartupBackupFile => Path.Combine(Root, "startup-backup.json");
    public static string AuditFile => Path.Combine(Root, "activity.jsonl");

    public static void EnsureCreated() => Directory.CreateDirectory(Root);
}
