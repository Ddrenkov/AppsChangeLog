using AppsChangeLog.Services;
using Microsoft.EntityFrameworkCore;

namespace AppsChangeLog.Tests;

public class ApplicationCategoryTests : ServiceTestBase
{
    [Fact]
    public async Task Application_can_be_created_with_category()
    {
        await Categories.CreateAsync("HR", Admin);
        var category = await Context.ApplicationCategories.SingleAsync();
        var input = ValidApplication();
        input.CategoryId = category.Id;

        var result = await Applications.CreateAsync(input, Admin);
        var saved = await Context.Applications.AsNoTracking()
            .SingleAsync(a => a.Name == input.Name);
        Assert.Equal(ApplicationOperationStatus.Success, result.Status);
        Assert.Equal(category.Id, saved.CategoryId);
        Assert.Equal("HR", (await Applications.GetByIdAsync(saved.Id, Admin))!.Category!.Name);
    }

    [Fact]
    public async Task Missing_category_is_rejected_before_save()
    {
        var input = ValidApplication();
        input.CategoryId = 999;
        var result = await Applications.CreateAsync(input, Admin);
        Assert.Equal(ApplicationOperationStatus.Invalid, result.Status);
        Assert.Contains("CategoryId", result.Errors.Keys);
        Assert.Equal(2, await Context.Applications.CountAsync());
    }

    [Fact]
    public async Task Category_can_be_changed_and_cleared()
    {
        await Categories.CreateAsync("HR", Admin);
        var category = await Context.ApplicationCategories.SingleAsync();
        var input = ValidApplication();
        input.CategoryId = category.Id;
        Assert.Equal(ApplicationOperationStatus.Success,
            (await Applications.UpdateAsync(11, input, VendorA)).Status);
        Assert.Equal(category.Id, (await Applications.GetByIdAsync(11, VendorA))!.CategoryId);

        input.CategoryId = null;
        Assert.Equal(ApplicationOperationStatus.Success,
            (await Applications.UpdateAsync(11, input, VendorA)).Status);
        Assert.Null((await Applications.GetByIdAsync(11, VendorA))!.CategoryId);
    }

    [Fact]
    public async Task Vendor_cannot_change_category_of_another_vendor_application()
    {
        var result = await Applications.UpdateAsync(22, ValidApplication(), VendorA);
        Assert.Equal(ApplicationOperationStatus.Forbidden, result.Status);
        Assert.Null((await Context.Applications.AsNoTracking().SingleAsync(a => a.Id == 22)).CategoryId);
    }

    [Fact]
    public async Task Invalid_category_edit_keeps_application_data()
    {
        var input = ValidApplication();
        input.Name = "Should not be saved";
        input.CategoryId = 999;
        var result = await Applications.UpdateAsync(11, input, Admin);
        Assert.Equal(ApplicationOperationStatus.Invalid, result.Status);
        Assert.Equal("Payroll", (await Applications.GetByIdAsync(11, Admin))!.Name);
    }

    [Fact]
    public async Task Version_longer_than_release_limit_is_rejected()
    {
        var input = ValidApplication();
        input.CurrVersion = new string('1', 51);
        var result = await Applications.CreateAsync(input, Admin);
        Assert.Equal(ApplicationOperationStatus.Invalid, result.Status);
        Assert.Contains("CurrVersion", result.Errors.Keys);
    }
}
