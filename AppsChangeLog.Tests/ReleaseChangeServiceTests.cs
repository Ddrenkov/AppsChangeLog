using AppsChangeLog.Models;
using AppsChangeLog.Services;
using Microsoft.EntityFrameworkCore;

namespace AppsChangeLog.Tests;

public class ReleaseChangeServiceTests : ServiceTestBase
{
    public ReleaseChangeServiceTests()
    {
        Context.ReleaseChanges.AddRange(
            new ReleaseChange { Id = 501, ReleaseId = 101, Title = "Alpha fix", Description = "Fixed employee search", Type = ChangeType.BugFix },
            new ReleaseChange { Id = 502, ReleaseId = 202, Title = "Beta fix", Description = "Fixed ATM display", Type = ChangeType.BugFix });
        Context.SaveChanges();
        Context.ChangeTracker.Clear();
    }

    private static ReleaseChange ValidChange() => new()
    {
        Title = "New search", Description = "Search by employee name", Type = ChangeType.NewFeature
    };

    [Fact]
    public async Task Owner_can_add_edit_and_delete_change()
    {
        var created = await Changes.CreateAsync(101, ValidChange(), VendorA);
        Assert.Equal(ReleaseChangeOperationStatus.Success, created.Status);
        var input = ValidChange();
        input.Title = "Updated title";
        Assert.Equal(ReleaseChangeOperationStatus.Success,
            (await Changes.UpdateAsync(created.ChangeId!.Value, input, VendorA)).Status);
        Assert.Equal("Updated title", (await Changes.GetByIdAsync(created.ChangeId.Value, VendorA))!.Title);
        Assert.Equal(ReleaseChangeOperationStatus.Success,
            (await Changes.DeleteAsync(created.ChangeId.Value, VendorA)).Status);
        Assert.Null(await Changes.GetByIdAsync(created.ChangeId.Value, VendorA));
    }

    [Fact]
    public async Task Vendor_cannot_read_or_change_another_vendor_entry()
    {
        Assert.Null(await Changes.GetByIdAsync(502, VendorA));
        Assert.Equal(ReleaseChangeOperationStatus.NotFound,
            (await Changes.CreateAsync(202, ValidChange(), VendorA)).Status);
        Assert.Equal(ReleaseChangeOperationStatus.NotFound,
            (await Changes.UpdateAsync(502, ValidChange(), VendorA)).Status);
        Assert.Equal(ReleaseChangeOperationStatus.NotFound,
            (await Changes.DeleteAsync(502, VendorA)).Status);
        Assert.Equal("Beta fix", (await Changes.GetByIdAsync(502, Admin))!.Title);
    }

    [Fact]
    public async Task Anonymous_user_cannot_manage_changes()
    {
        Assert.Null(await Changes.GetByIdAsync(501, Anonymous));
        Assert.Equal(ReleaseChangeOperationStatus.Forbidden,
            (await Changes.CreateAsync(101, ValidChange(), Anonymous)).Status);
        Assert.Equal(ReleaseChangeOperationStatus.Forbidden,
            (await Changes.UpdateAsync(501, ValidChange(), Anonymous)).Status);
        Assert.Equal(ReleaseChangeOperationStatus.Forbidden,
            (await Changes.DeleteAsync(501, Anonymous)).Status);
    }

    [Fact]
    public async Task Unassigned_vendor_has_no_access_to_release_changes()
    {
        Assert.Null(await Changes.GetByIdAsync(501, UnassignedVendor));
        Assert.Equal(ReleaseChangeOperationStatus.NotFound,
            (await Changes.CreateAsync(101, ValidChange(), UnassignedVendor)).Status);
    }

    [Fact]
    public async Task Posted_release_and_record_ids_cannot_move_a_change()
    {
        var input = ValidChange();
        input.Id = 502;
        input.ReleaseId = 202;
        Assert.Equal(ReleaseChangeOperationStatus.Success,
            (await Changes.UpdateAsync(501, input, VendorA)).Status);
        Assert.Equal(101, (await Changes.GetByIdAsync(501, VendorA))!.ReleaseId);
        Assert.Equal("Beta fix", (await Changes.GetByIdAsync(502, Admin))!.Title);

        var created = await Changes.CreateAsync(101, input, VendorA);
        Assert.NotEqual(502, created.ChangeId);
        Assert.Equal(101, (await Changes.GetByIdAsync(created.ChangeId!.Value, VendorA))!.ReleaseId);
    }

    [Theory]
    [InlineData("Title")]
    [InlineData("Description")]
    [InlineData("Type")]
    public async Task Invalid_change_is_not_saved(string field)
    {
        var input = ValidChange();
        if (field == "Title") input.Title = " ";
        if (field == "Description") input.Description = " ";
        if (field == "Type") input.Type = (ChangeType)999;
        var created = await Changes.CreateAsync(101, input, VendorA);
        var updated = await Changes.UpdateAsync(501, input, VendorA);
        Assert.Equal(ReleaseChangeOperationStatus.Invalid, created.Status);
        Assert.Equal(ReleaseChangeOperationStatus.Invalid, updated.Status);
        Assert.Contains(field, created.Errors.Keys);
        Assert.Equal(2, await Context.ReleaseChanges.CountAsync());
        Assert.Equal("Alpha fix", (await Changes.GetByIdAsync(501, VendorA))!.Title);
    }

    [Fact]
    public async Task Overlong_change_title_is_rejected()
    {
        var input = ValidChange();
        input.Title = new string('a', 151);
        var result = await Changes.CreateAsync(101, input, Admin);
        Assert.Equal(ReleaseChangeOperationStatus.Invalid, result.Status);
        Assert.Contains("Title", result.Errors.Keys);
    }

    [Fact]
    public async Task Missing_release_or_change_returns_not_found()
    {
        Assert.Null(await Changes.GetByIdAsync(999, Admin));
        Assert.Equal(ReleaseChangeOperationStatus.NotFound,
            (await Changes.CreateAsync(999, ValidChange(), Admin)).Status);
        Assert.Equal(ReleaseChangeOperationStatus.NotFound,
            (await Changes.UpdateAsync(999, ValidChange(), Admin)).Status);
        Assert.Equal(ReleaseChangeOperationStatus.NotFound,
            (await Changes.DeleteAsync(999, Admin)).Status);
    }
}
