using AppsChangeLog.Services.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AppsChangeLog.ViewModels;

public class ApplicationListViewModel
{
    public string? SearchTerm { get; set; }
    public int? CategoryId { get; set; }
    public int? VendorId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;

    [BindNever, ValidateNever]
    public ApplicationSearchResult Result { get; set; } = new();

    [BindNever]
    public bool CanFilterVendors { get; set; }

    public IEnumerable<SelectListItem> CategoryOptions =>
        new SelectList(Result.Categories, "Id", "Name", CategoryId);

    public IEnumerable<SelectListItem> VendorOptions =>
        new SelectList(Result.Vendors, "Id", "Name", VendorId);

    public ApplicationSearchOptions ToSearchOptions() => new()
    {
        SearchTerm = SearchTerm, CategoryId = CategoryId, VendorId = VendorId,
        Page = Page, PageSize = PageSize
    };

    public void SetResult(ApplicationSearchResult result, bool canFilterVendors)
    {
        Result = result;
        CanFilterVendors = canFilterVendors;
        SearchTerm = result.SearchTerm;
        CategoryId = result.CategoryId;
        VendorId = result.VendorId;
        Page = result.Page;
        PageSize = result.PageSize;
    }
}
