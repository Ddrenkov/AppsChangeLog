using System.Security.Claims;
using AppsChangeLog.Controllers;
using AppsChangeLog.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AppsChangeLog.Tests;

public class ReleaseControllerTests : ServiceTestBase
{
    private ReleasesController ControllerFor(ClaimsPrincipal user) => new(Releases, Applications)
    {
        ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = user } }
    };

    private static ReleaseFormViewModel ValidForm() => new()
    {
        VersionNumber = "2.0.0", ReleaseDate = new DateTime(2026, 12, 1), ImportInstructions = "Run import"
    };

    [Fact]
    public async Task Owner_can_open_release_forms_and_details()
    {
        var controller = ControllerFor(VendorA);
        var create = Assert.IsType<ViewResult>(await controller.Create(11));
        Assert.Equal(11, Assert.IsType<ReleaseFormViewModel>(create.Model).ApplicationId);
        Assert.IsType<ViewResult>(await controller.Edit(101));
        Assert.IsType<ViewResult>(await controller.Details(101));
    }

    [Fact]
    public async Task Foreign_release_pages_and_posts_are_blocked()
    {
        var controller = ControllerFor(VendorA);
        Assert.IsType<NotFoundResult>(await controller.Details(202));
        Assert.IsType<NotFoundResult>(await controller.Create(22));
        Assert.IsType<NotFoundResult>(await controller.Create(22, ValidForm()));
        Assert.IsType<NotFoundResult>(await controller.Edit(202));
        Assert.IsType<NotFoundResult>(await controller.Edit(202, ValidForm()));
        Assert.Equal("1.0.0", (await Releases.GetByIdAsync(202, Admin))!.VersionNumber);
    }

    [Fact]
    public async Task Duplicate_release_returns_form_with_validation_message()
    {
        var controller = ControllerFor(VendorA);
        var form = ValidForm();
        form.VersionNumber = "1.0.0";
        form.ApplicationId = 22;
        var result = Assert.IsType<ViewResult>(await controller.Create(11, form));
        var model = Assert.IsType<ReleaseFormViewModel>(result.Model);
        Assert.False(controller.ModelState.IsValid);
        Assert.True(controller.ModelState.ContainsKey("VersionNumber"));
        Assert.Equal(11, model.ApplicationId);
        Assert.Equal("Payroll", model.ApplicationName);
        Assert.Equal(2, await Context.ApplicationReleases.CountAsync());
    }

    [Fact]
    public async Task Edit_uses_route_id_and_keeps_parent_application()
    {
        var form = ValidForm();
        form.Id = 202;
        form.ApplicationId = 22;
        Assert.IsType<RedirectToActionResult>(await ControllerFor(VendorA).Edit(101, form));
        var saved = await Releases.GetByIdAsync(101, VendorA);
        Assert.Equal(11, saved!.ApplicationId);
        Assert.Equal("2.0.0", saved.VersionNumber);
        Assert.Equal("1.0.0", (await Releases.GetByIdAsync(202, Admin))!.VersionNumber);
    }

    [Fact]
    public async Task Invalid_form_keeps_parent_context_without_saving()
    {
        var controller = ControllerFor(VendorA);
        var form = ValidForm();
        form.ReleaseDate = null;
        controller.ModelState.AddModelError("ReleaseDate", "Enter a release date.");
        var result = Assert.IsType<ViewResult>(await controller.Edit(101, form));
        var model = Assert.IsType<ReleaseFormViewModel>(result.Model);
        Assert.Equal(101, model.Id);
        Assert.Equal(11, model.ApplicationId);
        Assert.Equal("1.0.0", (await Releases.GetByIdAsync(101, VendorA))!.VersionNumber);
    }
}
