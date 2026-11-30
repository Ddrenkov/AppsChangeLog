using AppsChangeLog.Models;
using AppsChangeLog.Services;
using Microsoft.EntityFrameworkCore;

namespace AppsChangeLog.Tests;

public class CategoryServiceTests : ServiceTestBase
{
    [Fact]
    public async Task Admin_can_create_and_edit_category()
    {
        var created = await Categories.CreateAsync("  HR  ", Admin);
        var category = await Context.ApplicationCategories.SingleAsync();
        Assert.Equal("HR", category.Name);

        var edited = await Categories.UpdateAsync(category.Id, "Human resources", Admin);
        Assert.Equal(CategoryOperationStatus.Success, created.Status);
        Assert.Equal(CategoryOperationStatus.Success, edited.Status);
        Assert.Equal("Human resources",
            (await Context.ApplicationCategories.AsNoTracking().SingleAsync()).Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Empty_category_is_not_saved(string name)
    {
        var result = await Categories.CreateAsync(name, Admin);
        Assert.Equal(CategoryOperationStatus.Invalid, result.Status);
        Assert.Contains("Name", result.Errors.Keys);
        Assert.False(await Context.ApplicationCategories.AnyAsync());
    }

    [Fact]
    public async Task Long_category_name_is_rejected()
    {
        var result = await Categories.CreateAsync(new string('a', 101), Admin);
        Assert.Equal(CategoryOperationStatus.Invalid, result.Status);
        Assert.False(await Context.ApplicationCategories.AnyAsync());
    }

    [Fact]
    public async Task Vendor_cannot_manage_categories()
    {
        Assert.Null(await Categories.GetAllAsync(VendorA));
        Assert.Null(await Categories.GetByIdAsync(1, VendorA));
        Assert.Equal(CategoryOperationStatus.Forbidden,
            (await Categories.CreateAsync("HR", VendorA)).Status);
        Assert.Equal(CategoryOperationStatus.Forbidden,
            (await Categories.UpdateAsync(1, "HR", VendorA)).Status);
        Assert.Equal(CategoryOperationStatus.Forbidden,
            (await Categories.DeleteAsync(1, VendorA)).Status);
    }

    [Fact]
    public async Task Vendor_can_select_categories_but_anonymous_user_cannot()
    {
        await Categories.CreateAsync("HR", Admin);
        Assert.Equal("HR", Assert.Single(await Categories.GetOptionsAsync(VendorA)).Name);
        Assert.Empty(await Categories.GetOptionsAsync(Anonymous));
    }

    [Fact]
    public async Task Used_category_cannot_be_deleted()
    {
        await Categories.CreateAsync("HR", Admin);
        var category = await Context.ApplicationCategories.SingleAsync();
        var application = await Context.Applications.FindAsync(11);
        application!.CategoryId = category.Id;
        await Context.SaveChangesAsync();

        var result = await Categories.DeleteAsync(category.Id, Admin);
        Assert.Equal(CategoryOperationStatus.Invalid, result.Status);
        Assert.True(await Context.ApplicationCategories.AnyAsync(c => c.Id == category.Id));
    }

    [Fact]
    public async Task Unused_category_can_be_deleted()
    {
        await Categories.CreateAsync("HR", Admin);
        var category = await Context.ApplicationCategories.SingleAsync();
        Assert.Equal(CategoryOperationStatus.Success,
            (await Categories.DeleteAsync(category.Id, Admin)).Status);
        Assert.False(await Context.ApplicationCategories.AnyAsync());
    }

    [Fact]
    public async Task Invalid_edit_does_not_change_existing_category()
    {
        await Categories.CreateAsync("HR", Admin);
        var category = await Context.ApplicationCategories.SingleAsync();
        var result = await Categories.UpdateAsync(category.Id, " ", Admin);
        Assert.Equal(CategoryOperationStatus.Invalid, result.Status);
        Assert.Equal("HR", (await Context.ApplicationCategories.AsNoTracking().SingleAsync()).Name);
    }

    [Fact]
    public async Task Missing_category_returns_not_found()
    {
        Assert.Null(await Categories.GetByIdAsync(999, Admin));
        Assert.Equal(CategoryOperationStatus.NotFound,
            (await Categories.UpdateAsync(999, "HR", Admin)).Status);
        Assert.Equal(CategoryOperationStatus.NotFound,
            (await Categories.DeleteAsync(999, Admin)).Status);
    }
}
