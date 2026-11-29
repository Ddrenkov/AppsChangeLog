using AppsChangeLog.Models;
using AppsChangeLog.Services;
using Microsoft.EntityFrameworkCore;

namespace AppsChangeLog.Tests;

public class ReleaseServiceTests : ServiceTestBase
{
    [Fact]
    public async Task Vendor_can_read_only_own_release_history()
    {
        var own = await Releases.GetByApplicationAsync(11, VendorA);

        Assert.NotNull(own);
        Assert.Equal(101, Assert.Single(own).Id);
        Assert.Null(await Releases.GetByApplicationAsync(22, VendorA));
        Assert.Null(await Releases.GetByIdAsync(202, VendorA));
    }

    [Fact]
    public async Task Vendor_cannot_create_or_edit_another_vendor_release()
    {
        var created = await Releases.CreateAsync(22, ValidRelease("2.0.0"), VendorA);
        var updated = await Releases.UpdateAsync(202, ValidRelease("3.0.0"), VendorA);
        var saved = await Context.ApplicationReleases.AsNoTracking().SingleAsync(r => r.Id == 202);

        Assert.Equal(ReleaseOperationStatus.NotFound, created.Status);
        Assert.Equal(ReleaseOperationStatus.NotFound, updated.Status);
        Assert.Equal("1.0.0", saved.VersionNumber);
    }

    [Fact]
    public async Task Duplicate_version_with_surrounding_spaces_is_rejected()
    {
        var result = await Releases.CreateAsync(11, ValidRelease(" 1.0.0 "), VendorA);

        Assert.Equal(ReleaseOperationStatus.Invalid, result.Status);
        Assert.Contains("VersionNumber", result.Errors.Keys);
        Assert.Equal(2, await Context.ApplicationReleases.CountAsync());
    }

    [Fact]
    public async Task Same_version_can_be_used_by_different_applications()
    {
        var first = await Releases.CreateAsync(11, ValidRelease("2.0.0"), VendorA);
        var second = await Releases.CreateAsync(22, ValidRelease("2.0.0"), VendorB);

        Assert.Equal(ReleaseOperationStatus.Success, first.Status);
        Assert.Equal(ReleaseOperationStatus.Success, second.Status);
    }

    [Fact]
    public async Task Release_creation_ignores_posted_application_and_nested_changes()
    {
        var input = ValidRelease("2.0.0");
        input.Id = 999;
        input.ApplicationId = 22;
        input.Changes.Add(new ReleaseChange { Title = "Injected", Description = "Not allowed" });

        var result = await Releases.CreateAsync(11, input, VendorA);
        var saved = await Context.ApplicationReleases.AsNoTracking()
            .SingleAsync(r => r.Id == result.ReleaseId);

        Assert.Equal(ReleaseOperationStatus.Success, result.Status);
        Assert.Equal(11, saved.ApplicationId);
        Assert.NotEqual(999, saved.Id);
        Assert.False(await Context.ReleaseChanges.AnyAsync());
    }

    [Fact]
    public async Task Editing_release_cannot_move_it_to_another_application()
    {
        var input = ValidRelease("1.1.0");
        input.ApplicationId = 22;

        var result = await Releases.UpdateAsync(101, input, VendorA);
        var saved = await Context.ApplicationReleases.AsNoTracking().SingleAsync(r => r.Id == 101);

        Assert.Equal(ReleaseOperationStatus.Success, result.Status);
        Assert.Equal(11, saved.ApplicationId);
        Assert.Equal("1.1.0", saved.VersionNumber);
    }

    [Fact]
    public async Task Editing_without_changing_version_does_not_count_as_duplicate()
    {
        var input = ValidRelease();
        input.ImportInstructions = "Updated instructions";

        var result = await Releases.UpdateAsync(101, input, VendorA);

        Assert.Equal(ReleaseOperationStatus.Success, result.Status);
        Assert.Equal("Updated instructions",
            (await Context.ApplicationReleases.AsNoTracking().SingleAsync(r => r.Id == 101))
            .ImportInstructions);
    }

    [Theory]
    [InlineData("VersionNumber")]
    [InlineData("ImportInstructions")]
    [InlineData("ReleaseDate")]
    public async Task Invalid_release_is_not_saved(string field)
    {
        var input = ValidRelease("2.0.0");
        if (field == "VersionNumber") input.VersionNumber = " ";
        if (field == "ImportInstructions") input.ImportInstructions = " ";
        if (field == "ReleaseDate") input.ReleaseDate = default;

        var result = await Releases.CreateAsync(11, input, VendorA);

        Assert.Equal(ReleaseOperationStatus.Invalid, result.Status);
        Assert.Contains(field, result.Errors.Keys);
        Assert.Equal(2, await Context.ApplicationReleases.CountAsync());
    }

    [Fact]
    public async Task Anonymous_user_cannot_create_or_edit_releases()
    {
        Assert.Equal(ReleaseOperationStatus.Forbidden,
            (await Releases.CreateAsync(11, ValidRelease(), Anonymous)).Status);
        Assert.Equal(ReleaseOperationStatus.Forbidden,
            (await Releases.UpdateAsync(101, ValidRelease(), Anonymous)).Status);
    }

    [Fact]
    public async Task Missing_release_or_application_returns_not_found()
    {
        Assert.Null(await Releases.GetByIdAsync(999, Admin));
        Assert.Equal(ReleaseOperationStatus.NotFound,
            (await Releases.CreateAsync(999, ValidRelease(), Admin)).Status);
        Assert.Equal(ReleaseOperationStatus.NotFound,
            (await Releases.UpdateAsync(999, ValidRelease(), Admin)).Status);
    }
}
