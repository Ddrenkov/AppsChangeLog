namespace AppsChangeLog.Services
{
    public enum VendorOperationStatus
    {
        Success,
        NotFound,
        Forbidden,
        Invalid
    }

    public class VendorOperationResult
    {
        public VendorOperationStatus Status { get; init; }
        public Dictionary<string, string> Errors { get; init; } = new();
    }
}
