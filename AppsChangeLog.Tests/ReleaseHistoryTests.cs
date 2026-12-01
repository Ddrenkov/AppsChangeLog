using AppsChangeLog.Controllers;
using AppsChangeLog.Models;
using AppsChangeLog.Services;
using AppsChangeLog.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AppsChangeLog.Tests;

public class ReleaseHistoryTests : ServiceTestBase
{
    [Fact]
    public async Task Application_and_vendor_summaries_load_latest_release()
    {
        var release = ValidRelease("2.0.0");
        release.ReleaseDate = new DateTime(2026, 12, 1);
        await Releases.CreateAsync(11, release, VendorA);
        var application = (await Applications.GetByIdAsync(11, Admin))!;
        var vendor = (await Vendors.GetByIdAsync(1, Admin))!;
        Assert.Equal("2.0.0", Assert.Single(application.Releases).VersionNumber);
        Assert.Equal("2.0.0", Assert.Single(Assert.Single(vendor.Applications).Releases).VersionNumber);
    }

    [Fact]
    public async Task Dashboard_selects_latest_by_date_not_by_insert_order_or_version_text()
    {
        var newest = ValidRelease("2.0.0");
        newest.ReleaseDate = new DateTime(2026, 12, 1);
        await Releases.CreateAsync(11, newest, VendorA);
        var older = ValidRelease("9.0.0");
        older.ReleaseDate = new DateTime(2026, 11, 1);
        await Releases.CreateAsync(11, older, VendorA);

        var dashboard = await Applications.GetVisibleAsync(VendorA);
        Assert.Equal("2.0.0", Assert.Single(Assert.Single(dashboard!).Releases).VersionNumber);
        var history = await Releases.GetByApplicationAsync(11, VendorA);
        Assert.Equal(new[] { "2.0.0", "1.0.0", "9.0.0" }, history!.Select(r => r.VersionNumber));
    }

    [Fact]
    public async Task Same_date_uses_record_id_as_stable_tiebreaker()
    {
        await Releases.CreateAsync(11, ValidRelease("1.1.0"), VendorA);
        var dashboard = await Applications.GetVisibleAsync(VendorA);
        Assert.Equal("1.1.0", Assert.Single(Assert.Single(dashboard!).Releases).VersionNumber);
    }

    [Fact]
    public async Task New_application_has_initial_release_and_change()
    {
        var input = ValidApplication();
        Assert.Equal(ApplicationOperationStatus.Success, (await Applications.CreateAsync(input, Admin)).Status);
        var saved = await Context.Applications.SingleAsync(a => a.Name == input.Name);
        var history = await Releases.GetByApplicationAsync(saved.Id, Admin);
        var release = Assert.Single(history!);
        Assert.Equal(input.CurrVersion, release.VersionNumber);
        Assert.Equal(input.WhatWasChanged, Assert.Single(release.Changes).Description);
    }

    [Fact]
    public async Task Application_details_include_history_only_for_authorized_owner()
    {
        var controller = new ApplicationsController(Applications, Categories, Releases)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = VendorA }
            }
        };
        var result = Assert.IsType<ViewResult>(await controller.Details(11));
        var model = Assert.IsType<ApplicationDetailsViewModel>(result.Model);
        Assert.Equal(101, model.LatestRelease!.Id);
        Assert.IsType<NotFoundResult>(await controller.Details(22));
    }

    [Fact]
    public async Task Metadata_edit_does_not_change_release_history()
    {
        var existing = (await Applications.GetByIdAsync(11, VendorA))!;
        var model = ApplicationEditViewModel.FromApplication(existing);
        model.Name = "Renamed app";
        var result = await Applications.UpdateAsync(11, model.ToApplication(existing), VendorA);
        Assert.Equal(ApplicationOperationStatus.Success, result.Status);
        Assert.Equal("1.0.0", (await Releases.GetByIdAsync(101, VendorA))!.VersionNumber);
        Assert.Single((await Releases.GetByApplicationAsync(11, VendorA))!);
    }

    [Fact]
    public async Task Duplicate_version_during_edit_is_rejected_without_changing_original()
    {
        var created = await Releases.CreateAsync(11, ValidRelease("2.0.0"), VendorA);
        var result = await Releases.UpdateAsync(created.ReleaseId!.Value, ValidRelease("1.0.0"), VendorA);
        Assert.Equal(ReleaseOperationStatus.Invalid, result.Status);
        Assert.Equal("2.0.0", (await Releases.GetByIdAsync(created.ReleaseId.Value, VendorA))!.VersionNumber);
    }
}
