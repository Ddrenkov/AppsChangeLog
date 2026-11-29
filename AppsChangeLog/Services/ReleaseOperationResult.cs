namespace AppsChangeLog.Services
{
    public enum ReleaseOperationStatus
    {
        Success,
        NotFound,
        Forbidden,
        Invalid
    }

    public class ReleaseOperationResult
    {
        public ReleaseOperationStatus Status { get; init; }
        public int? ReleaseId { get; init; }
        public Dictionary<string, string> Errors { get; init; } = new();
    }
}
