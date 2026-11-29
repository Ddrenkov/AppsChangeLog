using AppsChangeLog.Models;
using AppsChangeLog.Services;
using Microsoft.EntityFrameworkCore;

namespace AppsChangeLog.Tests;

public class VendorServiceTests : ServiceTestBase
{
    [Fact]
    public async Task Vendor_user_cannot_manage_vendors()
    {
        var created = await Vendors.CreateAsync(new Vendor { Name = "New" }, VendorA);
        var updated = await Vendors.UpdateAsync(1, new Vendor { Name = "Changed" }, VendorA);
        var deleted = await Vendors.DeleteAsync(1, VendorA);

        Assert.Null(await Vendors.GetAllAsync(VendorA));
        Assert.Null(await Vendors.GetByIdAsync(1, VendorA));
        Assert.Equal(VendorOperationStatus.Forbidden, created.Status);
        Assert.Equal(VendorOperationStatus.Forbidden, updated.Status);
        Assert.Equal(VendorOperationStatus.Forbidden, deleted.Status);
    }

    [Fact]
    public async Task Vendor_with_applications_cannot_be_deleted()
    {
        var result = await Vendors.DeleteAsync(1, Admin);

        Assert.Equal(VendorOperationStatus.Invalid, result.Status);
        Assert.True(await Context.Vendors.AnyAsync(v => v.Id == 1));
    }

    [Fact]
    public async Task Vendor_with_users_but_no_applications_cannot_be_deleted()
    {
        Context.Vendors.Add(new Vendor { Id = 3, Name = "Users only" });
        Context.Users.Add(new User { Id = "third", FullName = "Third", VendorID = 3 });
        await Context.SaveChangesAsync();

        var result = await Vendors.DeleteAsync(3, Admin);

        Assert.Equal(VendorOperationStatus.Invalid, result.Status);
        Assert.True(await Context.Vendors.AnyAsync(v => v.Id == 3));
    }

    [Fact]
    public async Task Empty_vendor_can_be_deleted()
    {
        Context.Vendors.Add(new Vendor { Id = 3, Name = "Empty vendor" });
        await Context.SaveChangesAsync();

        var result = await Vendors.DeleteAsync(3, Admin);

        Assert.Equal(VendorOperationStatus.Success, result.Status);
        Assert.False(await Context.Vendors.AnyAsync(v => v.Id == 3));
    }

    [Theory]
    [InlineData("", null, "Name")]
    [InlineData("Valid name", "not-an-email", "ContactEmail")]
    public async Task Invalid_vendor_is_not_created(string name, string? email, string field)
    {
        var result = await Vendors.CreateAsync(
            new Vendor { Name = name, ContactEmail = email }, Admin);

        Assert.Equal(VendorOperationStatus.Invalid, result.Status);
        Assert.Contains(field, result.Errors.Keys);
        Assert.Equal(2, await Context.Vendors.CountAsync());
    }

    [Fact]
    public async Task Admin_can_create_and_update_vendor()
    {
        var created = await Vendors.CreateAsync(
            new Vendor { Name = "  Gamma  ", ContactEmail = null }, Admin);
        var vendor = await Context.Vendors.SingleAsync(v => v.Name == "Gamma");
        var updated = await Vendors.UpdateAsync(vendor.Id,
            new Vendor { Name = "Gamma Ltd", ContactEmail = "office@example.com" }, Admin);
        var saved = await Context.Vendors.AsNoTracking().SingleAsync(v => v.Id == vendor.Id);

        Assert.Equal(VendorOperationStatus.Success, created.Status);
        Assert.Equal(VendorOperationStatus.Success, updated.Status);
        Assert.Equal("Gamma Ltd", saved.Name);
        Assert.Equal("office@example.com", saved.ContactEmail);
    }

    [Fact]
    public async Task Missing_vendor_returns_not_found()
    {
        Assert.Null(await Vendors.GetByIdAsync(999, Admin));
        Assert.Equal(VendorOperationStatus.NotFound,
            (await Vendors.DeleteAsync(999, Admin)).Status);
    }
}
