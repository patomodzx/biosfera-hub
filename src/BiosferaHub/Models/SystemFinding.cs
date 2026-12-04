namespace BiosferaHub.Models;

public sealed record SystemFinding(
    string Title,
    string Status,
    string Detail,
    string ActionLabel,
    string? TargetPage)
{
    public bool HasAction => !string.IsNullOrWhiteSpace(ActionLabel) && !string.IsNullOrWhiteSpace(TargetPage);
}
