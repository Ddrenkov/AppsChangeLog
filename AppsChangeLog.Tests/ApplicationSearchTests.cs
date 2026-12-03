using AppsChangeLog.Models;
using AppsChangeLog.Services.Models;
using Microsoft.EntityFrameworkCore;

namespace AppsChangeLog.Tests;

public class ApplicationSearchTests : ServiceTestBase
{
    private async Task AddCategories()
    {
        Context.ApplicationCategories.AddRange(
            new ApplicationCategory { Id = 1, Name = "HR" },
            new ApplicationCategory { Id = 2, Name = "Banking" });
        (await Context.Applications.FindAsync(11))!.CategoryId = 1;
        (await Context.Applications.FindAsync(22))!.CategoryId = 2;
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task Admin_searches_names_without_case_or_surrounding_space()
    {
        var result = await Applications.SearchAsync(new() { SearchTerm = "  pAy  " }, Admin);
        Assert.NotNull(result);
        Assert.Equal("pAy", result.SearchTerm);
        Assert.Equal(11, Assert.Single(result.Items).Id);
        Assert.Equal(1, result.TotalCount);
    }

    [Fact]
    public async Task Category_vendor_and_name_filters_are_combined()
    {
        await AddCategories();
        var matching = await Applications.SearchAsync(new() { SearchTerm = "pay", CategoryId = 1, VendorId = 1 }, Admin);
        Assert.Equal(11, Assert.Single(matching!.Items).Id);
        var differentVendor = await Applications.SearchAsync(new() { SearchTerm = "pay", CategoryId = 1, VendorId = 2 }, Admin);
        Assert.Empty(differentVendor!.Items);
        Assert.Equal(0, differentVendor.TotalCount);
    }

    [Fact]
    public async Task Admin_can_filter_by_vendor_without_search_term()
    {
        var result = await Applications.SearchAsync(new() { VendorId = 2 }, Admin);
        Assert.Equal(22, Assert.Single(result!.Items).Id);
        Assert.Equal(2, result.VendorId);
        Assert.Equal(2, result.Vendors.Count);
    }

    [Fact]
    public async Task Vendor_cannot_override_ownership_using_filter()
    {
        var result = await Applications.SearchAsync(new() { VendorId = 2 }, VendorA);
        Assert.Equal(11, Assert.Single(result!.Items).Id);
        Assert.Equal(1, result.TotalCount);
        Assert.Null(result.VendorId);
        Assert.Empty(result.Vendors);
    }

    [Fact]
    public async Task Search_for_foreign_application_does_not_expose_rows_or_counts()
    {
        var result = await Applications.SearchAsync(new() { SearchTerm = "ATM", VendorId = 2 }, VendorA);
        Assert.Empty(result!.Items);
        Assert.Equal(0, result.TotalCount);
        Assert.Equal(1, result.Page);
        Assert.Equal(1, result.TotalPages);
    }

    [Fact]
    public async Task Missing_category_returns_empty_result_without_error()
    {
        var result = await Applications.SearchAsync(new() { CategoryId = 999, Page = 99 }, Admin);
        Assert.Empty(result!.Items);
        Assert.Equal(1, result.Page);
    }

    [Fact]
    public async Task Negative_filter_ids_and_blank_search_are_treated_as_no_filter()
    {
        var result = await Applications.SearchAsync(new() { CategoryId = -1, VendorId = 0, SearchTerm = "  " }, Admin);
        Assert.Equal(2, result!.TotalCount);
        Assert.Null(result.CategoryId);
        Assert.Null(result.VendorId);
        Assert.Null(result.SearchTerm);
    }

    [Fact]
    public async Task Pagination_uses_stable_name_and_id_order()
    {
        for (int id = 101; id <= 107; id++)
        {
            var application = ValidApplication();
            application.Id = id;
            application.Name = "Same name";
            Context.Applications.Add(application);
        }
        await Context.SaveChangesAsync();

        var result = await Applications.SearchAsync(new() { Page = 2, PageSize = 3 }, Admin);
        Assert.Equal(9, result!.TotalCount);
        Assert.Equal(3, result.TotalPages);
        Assert.Equal(new[] { 102, 103, 104 }, result.Items.Select(a => a.Id));

        var last = await Applications.SearchAsync(new() { Page = int.MaxValue, PageSize = 3 }, Admin);
        Assert.Equal(3, last!.Page);
        Assert.Equal(new[] { 105, 106, 107 }, last.Items.Select(a => a.Id));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(int.MinValue)]
    public async Task Nonpositive_page_is_normalized_to_first_page(int page)
    {
        var result = await Applications.SearchAsync(new() { Page = page, PageSize = 1 }, Admin);
        Assert.Equal(1, result!.Page);
        Assert.Equal(22, Assert.Single(result.Items).Id);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(51)]
    [InlineData(int.MaxValue)]
    public async Task Invalid_page_size_uses_default_limit(int pageSize)
    {
        var result = await Applications.SearchAsync(new() { PageSize = pageSize }, Admin);
        Assert.Equal(10, result!.PageSize);
    }

    [Fact]
    public async Task Anonymous_unassigned_and_missing_users_are_denied()
    {
        Assert.Null(await Applications.SearchAsync(new(), Anonymous));
        Assert.Null(await Applications.SearchAsync(new(), UnassignedVendor));
        Assert.Null(await Applications.SearchAsync(new(), Principal("deleted", "User")));
    }

    [Fact]
    public async Task Sql_like_text_is_treated_as_search_text()
    {
        var result = await Applications.SearchAsync(new() { SearchTerm = "' OR 1=1 --" }, Admin);
        Assert.Empty(result!.Items);
        Assert.Equal(2, await Context.Applications.CountAsync());
    }

    [Fact]
    public async Task Paged_results_keep_latest_release_information()
    {
        var release = ValidRelease("2.0.0");
        release.ReleaseDate = new DateTime(2026, 12, 3);
        await Releases.CreateAsync(11, release, VendorA);
        var result = await Applications.SearchAsync(new() { SearchTerm = "Payroll" }, VendorA);
        Assert.Equal("2.0.0", Assert.Single(Assert.Single(result!.Items).Releases).VersionNumber);
    }
}
