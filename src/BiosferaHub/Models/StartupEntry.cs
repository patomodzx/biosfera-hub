namespace BiosferaHub.Models;

public sealed record StartupEntry(
    string Id,
    string Name,
    string Details,
    string Source,
    bool IsEnabled,
    string ToggleLabel)
{
    public string StateLabel => IsEnabled ? "Activo" : "Desactivado por Biosfera";
}
