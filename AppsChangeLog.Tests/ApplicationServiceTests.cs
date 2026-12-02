using AppsChangeLog.Security;
using AppsChangeLog.Models;
using AppsChangeLog.Services;
using Microsoft.EntityFrameworkCore;

namespace AppsChangeLog.Tests;

public class ApplicationServiceTests : ServiceTestBase
{
    [Fact]
    public async Task Admin_sees_all_applications_sorted_by_name()
    {
        var result = await Applications.GetVisibleAsync(Admin);

        Assert.NotNull(result);
        Assert.Equal(new[] { "ATM", "Payroll" }, result.Select(a => a.Name));
    }

    [Fact]
    public async Task Vendor_sees_only_its_own_applications()
    {
        var result = await Applications.GetVisibleAsync(VendorA);

        Assert.NotNull(result);
        Assert.Equal(11, Assert.Single(result).Id);
    }

    [Fact]
    public async Task Vendor_without_company_has_no_dashboard_access()
    {
        Assert.Null(await Applications.GetVisibleAsync(UnassignedVendor));
    }

    [Fact]
    public async Task Missing_user_account_has_no_vendor_access()
    {
        Assert.Null(await Applications.GetVisibleAsync(Principal("deleted-user", RoleNames.User)));
    }

    [Fact]
    public async Task Anonymous_user_has_no_dashboard_access()
    {
        Assert.Null(await Applications.GetVisibleAsync(Anonymous));
    }

    [Fact]
    public async Task Vendor_cannot_read_another_vendor_application()
    {
        Assert.Null(await Applications.GetByIdAsync(22, VendorA));
    }

    [Fact]
    public async Task Missing_application_returns_null()
    {
        Assert.Null(await Applications.GetByIdAsync(999, Admin));
    }

    [Fact]
    public async Task Vendor_can_edit_own_application_but_cannot_reassign_it()
    {
        var input = ValidApplication(2);
        input.CurrVersion = "2.0.0";

        var result = await Applications.UpdateAsync(11, input, VendorA);
        var saved = await Context.Applications.AsNoTracking().SingleAsync(a => a.Id == 11);

        Assert.Equal(ApplicationOperationStatus.Success, result.Status);
        Assert.Equal("2.0.0", saved.CurrVersion);
        Assert.Equal(1, saved.VendorId);
    }

    [Fact]
    public async Task Vendor_cannot_edit_another_vendor_application()
    {
        var result = await Applications.UpdateAsync(22, ValidApplication(), VendorA);
        var saved = await Context.Applications.AsNoTracking().SingleAsync(a => a.Id == 22);

        Assert.Equal(ApplicationOperationStatus.Forbidden, result.Status);
        Assert.Equal("ATM", saved.Name);
    }

    [Fact]
    public async Task Unassigned_vendor_cannot_edit_an_application()
    {
        var result = await Applications.UpdateAsync(11, ValidApplication(), UnassignedVendor);
        Assert.Equal(ApplicationOperationStatus.Forbidden, result.Status);
    }

    [Fact]
    public async Task Vendor_cannot_create_or_delete_applications()
    {
        var created = await Applications.CreateAsync(ValidApplication(), VendorA);
        var deleted = await Applications.DeleteAsync(11, VendorA);

        Assert.Equal(ApplicationOperationStatus.Forbidden, created.Status);
        Assert.Equal(ApplicationOperationStatus.Forbidden, deleted.Status);
        Assert.Equal(2, await Context.Applications.CountAsync());
    }

    [Fact]
    public async Task Admin_can_create_application_without_posted_related_records()
    {
        var input = ValidApplication();
        input.Name = "  Staff portal  ";
        input.Vendor = new Vendor { Name = "Injected vendor" };
        input.Releases.Add(ValidRelease());

        var result = await Applications.CreateAsync(input, Admin);
        var saved = await Context.Applications.AsNoTracking()
            .SingleAsync(a => a.Name == "Staff portal");

        Assert.Equal(ApplicationOperationStatus.Success, result.Status);
        Assert.Equal(1, saved.VendorId);
        Assert.Equal(2, await Context.Vendors.CountAsync());
        Assert.Equal(3, await Context.ApplicationReleases.CountAsync());
        Assert.Equal(1, await Context.ReleaseChanges.CountAsync());
    }

    [Theory]
    [InlineData("Name")]
    [InlineData("VendorId")]
    [InlineData("ReleaseDate")]
    public async Task Invalid_application_is_not_saved(string field)
    {
        var input = ValidApplication();
        if (field == "Name") input.Name = " ";
        if (field == "VendorId") input.VendorId = 999;
        if (field == "ReleaseDate") input.ReleaseDate = default;

        var result = await Applications.CreateAsync(input, Admin);

        Assert.Equal(ApplicationOperationStatus.Invalid, result.Status);
        Assert.Contains(field, result.Errors.Keys);
        Assert.Equal(2, await Context.Applications.CountAsync());
    }

    [Fact]
    public async Task Updating_missing_application_returns_not_found()
    {
        var result = await Applications.UpdateAsync(999, ValidApplication(), Admin);
        Assert.Equal(ApplicationOperationStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task Vendor_dropdown_does_not_expose_other_vendors()
    {
        var result = await Applications.GetVendorsAsync(VendorA);
        Assert.Equal(1, Assert.Single(result).Id);
    }

    [Fact]
    public async Task Admin_can_delete_application()
    {
        var result = await Applications.DeleteAsync(11, Admin);

        Assert.Equal(ApplicationOperationStatus.Success, result.Status);
        Assert.False(await Context.Applications.AnyAsync(a => a.Id == 11));
    }
}
