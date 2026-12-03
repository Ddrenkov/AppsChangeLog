using AppsChangeLog.Models;
using AppEntity = AppsChangeLog.Models.Application;

namespace AppsChangeLog.Services.Models;

public class ApplicationSearchResult
{
    public IReadOnlyList<AppEntity> Items { get; init; } = Array.Empty<AppEntity>();
    public IReadOnlyList<ApplicationCategory> Categories { get; init; } = Array.Empty<ApplicationCategory>();
    public IReadOnlyList<Vendor> Vendors { get; init; } = Array.Empty<Vendor>();
    public string? SearchTerm { get; init; }
    public int? CategoryId { get; init; }
    public int? VendorId { get; init; }
    public int TotalCount { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
}
