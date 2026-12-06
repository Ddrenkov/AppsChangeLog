using AppsChangeLog.Models;
using AppsChangeLog.Security;
using AppsChangeLog.Services;
using Microsoft.EntityFrameworkCore;

namespace AppsChangeLog.Tests;

public class ServiceBusinessRuleTests : ServiceTestBase
{
    [Fact]
    public async Task Changed_vendor_assignment_revokes_previous_access_with_the_same_principal()
    {
        Context.ReleaseChanges.Add(new ReleaseChange { Id = 501, ReleaseId = 101, Title = "Original", Description = "Keep this" });
        var account = (await Context.Users.FindAsync("vendor-a"))!;
        account.VendorID = 2;
        await Context.SaveChangesAsync();

        Assert.Null(await Applications.GetByIdAsync(11, VendorA));
        Assert.Equal(22, Assert.Single((await Applications.GetVisibleAsync(VendorA))!).Id);
        Assert.Null(await Releases.GetByIdAsync(101, VendorA));
        Assert.Null(await Changes.GetByIdAsync(501, VendorA));
        Assert.Equal(ReleaseChangeOperationStatus.NotFound,
            (await Changes.DeleteAsync(501, VendorA)).Status);
        Assert.True(await Context.ReleaseChanges.AnyAsync(c => c.Id == 501));
    }

    [Fact]
    public async Task Reassigning_application_moves_release_access_to_the_new_vendor()
    {
        Assert.Equal(ApplicationOperationStatus.Success,
            (await Applications.UpdateAsync(11, ValidApplication(2), Admin)).Status);
        Assert.Null(await Releases.GetByIdAsync(101, VendorA));
        Assert.NotNull(await Releases.GetByIdAsync(101, VendorB));
        Assert.Equal(ReleaseOperationStatus.NotFound,
            (await Releases.UpdateAsync(101, ValidRelease("9.0.0"), VendorA)).Status);
        Assert.Equal("1.0.0", (await Context.ApplicationReleases.FindAsync(101))!.VersionNumber);
    }

    [Theory]
    [InlineData("Name")]
    [InlineData("WhatWasChanged")]
    [InlineData("CurrVersion")]
    [InlineData("InstructionsForImport")]
    [InlineData("ReleaseDate")]
    [InlineData("VendorId")]
    public async Task Rejected_application_edit_keeps_all_stored_fields(string field)
    {
        var before = (await Context.Applications.AsNoTracking().SingleAsync(a => a.Id == 11));
        var input = ValidApplication();
        if (field == "Name") input.Name = " ";
        if (field == "WhatWasChanged") input.WhatWasChanged = " ";
        if (field == "CurrVersion") input.CurrVersion = new string('v', 51);
        if (field == "InstructionsForImport") input.InstructionsForImport = " ";
        if (field == "ReleaseDate") input.ReleaseDate = default;
        if (field == "VendorId") input.VendorId = 999;
        var result = await Applications.UpdateAsync(11, input, Admin);
        Assert.Equal(ApplicationOperationStatus.Invalid, result.Status);
        Assert.Contains(field, result.Errors.Keys);
        var saved = await Context.Applications.AsNoTracking().SingleAsync(a => a.Id == 11);
        Assert.Equal(before.Name, saved.Name);
        Assert.Equal(before.CurrVersion, saved.CurrVersion);
        Assert.Equal(before.WhatWasChanged, saved.WhatWasChanged);
        Assert.Equal(before.InstructionsForImport, saved.InstructionsForImport);
        Assert.Equal(before.ReleaseDate, saved.ReleaseDate);
        Assert.Equal(before.VendorId, saved.VendorId);
    }

    [Fact]
    public async Task Duplicate_release_edit_preserves_data_and_allows_later_valid_edit()
    {
        var created = await Releases.CreateAsync(11, ValidRelease("2.0.0"), VendorA);
        var duplicate = ValidRelease(" 1.0.0 ");
        duplicate.ImportInstructions = "Must not replace the original steps";
        var result = await Releases.UpdateAsync(created.ReleaseId!.Value, duplicate, VendorA);
        Assert.Equal(ReleaseOperationStatus.Invalid, result.Status);
        var saved = (await Context.ApplicationReleases.AsNoTracking()
            .SingleAsync(r => r.Id == created.ReleaseId))!;
        Assert.Equal("2.0.0", saved.VersionNumber);
        Assert.NotEqual(duplicate.ImportInstructions, saved.ImportInstructions);
        Assert.Equal(ReleaseOperationStatus.Success,
            (await Releases.UpdateAsync(saved.Id, ValidRelease("2.1.0"), VendorA)).Status);
    }

    [Fact]
    public async Task Authenticated_unknown_role_cannot_use_management_services()
    {
        var unknown = Principal("vendor-a", "Auditor");
        Assert.Null(await Applications.GetVisibleAsync(unknown));
        Assert.Empty(await Applications.GetVendorsAsync(unknown));
        Assert.Empty(await Categories.GetOptionsAsync(unknown));
        Assert.Equal(CategoryOperationStatus.Forbidden, (await Categories.CreateAsync("Private", unknown)).Status);
        Assert.Equal(VendorOperationStatus.Forbidden, (await Vendors.DeleteAsync(1, unknown)).Status);
        Assert.Equal(ReleaseOperationStatus.Forbidden, (await Releases.CreateAsync(11, ValidRelease(), unknown)).Status);
        Assert.Equal(ReleaseChangeOperationStatus.Forbidden,
            (await Changes.CreateAsync(101, new ReleaseChange(), unknown)).Status);
    }

    [Theory]
    [InlineData("Name")]
    [InlineData("ContactEmail")]
    public async Task Invalid_vendor_edit_preserves_existing_contact_details(string field)
    {
        var input = new Vendor { Name = "Renamed", ContactEmail = "new@example.com" };
        if (field == "Name") input.Name = " ";
        else input.ContactEmail = "invalid-email";
        var result = await Vendors.UpdateAsync(1, input, Admin);
        Assert.Equal(VendorOperationStatus.Invalid, result.Status);
        Assert.Contains(field, result.Errors.Keys);
        var saved = (await Context.Vendors.AsNoTracking().SingleAsync(v => v.Id == 1));
        Assert.Equal("Alpha", saved.Name);
        Assert.Null(saved.ContactEmail);
    }

    [Fact]
    public async Task Change_at_title_limit_is_trimmed_and_saved_without_posted_navigation()
    {
        var input = new ReleaseChange
        {
            Title = "  " + new string('x', 150) + "  ",
            Description = "  Valid description  ", Type = ChangeType.BugFix,
            Release = new ApplicationRelease { Id = 202 }
        };
        var result = await Changes.CreateAsync(101, input, VendorA);
        Assert.Equal(ReleaseChangeOperationStatus.Success, result.Status);
        var saved = (await Changes.GetByIdAsync(result.ChangeId!.Value, VendorA))!;
        Assert.Equal(150, saved.Title.Length);
        Assert.Equal("Valid description", saved.Description);
        Assert.Equal(101, saved.ReleaseId);
        Assert.Equal(2, await Context.ApplicationReleases.CountAsync());
    }
}
