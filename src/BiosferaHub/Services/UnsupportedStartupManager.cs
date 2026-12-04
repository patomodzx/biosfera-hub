using BiosferaHub.Models;

namespace BiosferaHub.Services;

public sealed class UnsupportedStartupManager : IStartupManager
{
    public string CapabilityMessage => "La gestión de programas de inicio de momento solo está disponible en Windows.";

    public Task<IReadOnlyList<StartupEntry>> ReadEntriesAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<StartupEntry>>(Array.Empty<StartupEntry>());

    public Task ToggleAsync(string entryId, CancellationToken cancellationToken = default)
        => Task.FromException(new PlatformNotSupportedException(CapabilityMessage));
}
