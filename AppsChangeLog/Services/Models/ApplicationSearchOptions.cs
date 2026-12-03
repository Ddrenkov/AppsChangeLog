namespace AppsChangeLog.Services.Models;

public class ApplicationSearchOptions
{
    public string? SearchTerm { get; set; }
    public int? CategoryId { get; set; }
    public int? VendorId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
