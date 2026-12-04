using System.Diagnostics;
using BiosferaHub.Models;

namespace BiosferaHub.Services;

public sealed class BrowserInventoryService
{
    public IReadOnlyList<BrowserProfile> ReadProfiles()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

        return new[]
        {
            Create("Google Chrome", "Chromium · perfil de esta cuenta", "chrome",
                Path.Combine(local, "Google", "Chrome", "User Data"),
                new[] { Path.Combine(programFiles, "Google", "Chrome", "Application", "chrome.exe"), Path.Combine(programFilesX86, "Google", "Chrome", "Application", "chrome.exe") }),
            Create("Microsoft Edge", "Chromium · perfil de esta cuenta", "msedge",
                Path.Combine(local, "Microsoft", "Edge", "User Data"),
                new[] { Path.Combine(programFilesX86, "Microsoft", "Edge", "Application", "msedge.exe"), Path.Combine(programFiles, "Microsoft", "Edge", "Application", "msedge.exe") }),
            Create("Mozilla Firefox", "Gecko · perfil de esta cuenta", "firefox",
                Path.Combine(roaming, "Mozilla", "Firefox", "Profiles"),
                new[] { Path.Combine(programFiles, "Mozilla Firefox", "firefox.exe"), Path.Combine(programFilesX86, "Mozilla Firefox", "firefox.exe") })
        };
    }

    private static BrowserProfile Create(string name, string description, string processName, string profilePath, IEnumerable<string> executableCandidates)
    {
        bool installed;
        try { installed = executableCandidates.Any(File.Exists) || Directory.Exists(profilePath); }
        catch (UnauthorizedAccessException) { installed = Directory.Exists(profilePath); }

        var running = Process.GetProcessesByName(processName).Length > 0;
        return new BrowserProfile(name, description, installed, running, profilePath, Directory.Exists(profilePath));
    }
}
