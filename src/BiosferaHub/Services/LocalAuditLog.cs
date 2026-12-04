using System.Text.Json;

namespace BiosferaHub.Services;

public sealed class LocalAuditLog
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task WriteAsync(string action, string itemName, string scope, string result)
    {
        AppStoragePaths.EnsureCreated();
        var entry = new
        {
            timestampUtc = DateTimeOffset.UtcNow,
            action,
            itemName,
            scope,
            result
        };
        var line = JsonSerializer.Serialize(entry) + Environment.NewLine;
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            await File.AppendAllTextAsync(AppStoragePaths.AuditFile, line).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }
}
