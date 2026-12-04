using BiosferaHub.Models;

namespace BiosferaHub.Services;

public interface IStartupManager
{
    string CapabilityMessage { get; }
    Task<IReadOnlyList<StartupEntry>> ReadEntriesAsync(CancellationToken cancellationToken = default);
    Task ToggleAsync(string entryId, CancellationToken cancellationToken = default);
}
