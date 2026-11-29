namespace AppsChangeLog.Services
{
    public enum ApplicationOperationStatus
    {
        Success,
        NotFound,
        Forbidden,
        Invalid
    }

    public class ApplicationOperationResult
    {
        public ApplicationOperationStatus Status { get; init; }
        public Dictionary<string, string> Errors { get; init; } = new();
    }
}
