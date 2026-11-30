namespace AppsChangeLog.Services;

public enum CategoryOperationStatus
{
    Success,
    NotFound,
    Forbidden,
    Invalid
}

public class CategoryOperationResult
{
    public CategoryOperationStatus Status { get; init; }
    public Dictionary<string, string> Errors { get; init; } = new();
}
