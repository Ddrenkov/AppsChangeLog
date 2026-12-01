namespace AppsChangeLog.Services;

public enum ReleaseChangeOperationStatus { Success, NotFound, Forbidden, Invalid }

public class ReleaseChangeOperationResult
{
    public ReleaseChangeOperationStatus Status { get; init; }
    public int? ChangeId { get; init; }
    public int? ReleaseId { get; init; }
    public Dictionary<string, string> Errors { get; init; } = new();
}
