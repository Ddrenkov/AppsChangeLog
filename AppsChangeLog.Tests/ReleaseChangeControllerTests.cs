using System.Security.Claims;
using AppsChangeLog.Controllers;
using AppsChangeLog.Models;
using AppsChangeLog.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AppsChangeLog.Tests;

public class ReleaseChangeControllerTests : ServiceTestBase
{
    public ReleaseChangeControllerTests()
    {
        Context.ReleaseChanges.AddRange(
            new ReleaseChange { Id = 501, ReleaseId = 101, Title = "Own change", Description = "Original" },
            new ReleaseChange { Id = 502, ReleaseId = 202, Title = "Other change", Description = "Original" });
        Context.SaveChanges();
        Context.ChangeTracker.Clear();
    }

    private ReleaseChangesController ControllerFor(ClaimsPrincipal user) => new(Changes, Releases)
    {
        ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = user } }
    };

    private static ReleaseChangeFormViewModel ValidForm() => new()
    {
        Title = "Search fix", Description = "Fixed search results", Type = ChangeType.BugFix
    };

    [Fact]
    public async Task Foreign_change_forms_and_posts_are_blocked()
    {
        var controller = ControllerFor(VendorA);
        Assert.IsType<NotFoundResult>(await controller.Create(202));
        Assert.IsType<NotFoundResult>(await controller.Create(202, ValidForm()));
        Assert.IsType<NotFoundResult>(await controller.Edit(502));
        Assert.IsType<NotFoundResult>(await controller.Edit(502, ValidForm()));
        Assert.IsType<NotFoundResult>(await controller.Delete(502));
        Assert.IsType<NotFoundResult>(await controller.DeleteConfirmed(502));
        Assert.NotNull(await Changes.GetByIdAsync(502, Admin));
    }

    [Fact]
    public async Task Owner_can_add_edit_and_delete_from_controller()
    {
        var controller = ControllerFor(VendorA);
        Assert.IsType<ViewResult>(await controller.Create(101));
        Assert.IsType<RedirectToActionResult>(await controller.Create(101, ValidForm()));
        Assert.IsType<ViewResult>(await controller.Edit(501));
        var model = ValidForm();
        model.ReleaseId = 202;
        model.Id = 502;
        Assert.IsType<RedirectToActionResult>(await controller.Edit(501, model));
        Assert.Equal(101, (await Changes.GetByIdAsync(501, VendorA))!.ReleaseId);
        Assert.IsType<ViewResult>(await controller.Delete(501));
        Assert.IsType<RedirectToActionResult>(await controller.DeleteConfirmed(501));
        Assert.Null(await Changes.GetByIdAsync(501, Admin));
    }

    [Fact]
    public async Task Invalid_change_keeps_release_context_and_existing_data()
    {
        var controller = ControllerFor(VendorA);
        var model = ValidForm();
        model.Type = (ChangeType)999;
        var result = Assert.IsType<ViewResult>(await controller.Edit(501, model));
        var returned = Assert.IsType<ReleaseChangeFormViewModel>(result.Model);
        Assert.Equal(101, returned.ReleaseId);
        Assert.True(controller.ModelState.ContainsKey("Type"));
        Assert.Equal("Own change", (await Changes.GetByIdAsync(501, VendorA))!.Title);
    }
}
