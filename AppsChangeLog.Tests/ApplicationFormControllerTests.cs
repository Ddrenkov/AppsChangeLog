using AppsChangeLog.Controllers;
using AppsChangeLog.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AppsChangeLog.Tests;

public class ApplicationFormControllerTests : ServiceTestBase
{
    private ApplicationsController ControllerFor(System.Security.Claims.ClaimsPrincipal user)
    {
        return new ApplicationsController(Applications, Categories, Releases)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user }
            }
        };
    }

    private static ApplicationFormViewModel ValidForm() => new()
    {
        Name = "Staff portal",
        CurrVersion = "1.1.0",
        WhatWasChanged = "Updated search",
        InstructionsForImport = "Run import",
        ReleaseDate = new DateTime(2026, 11, 30),
        VendorId = 1
    };

    [Fact]
    public async Task Create_page_loads_vendor_and_category_options()
    {
        await Categories.CreateAsync("HR", Admin);
        var result = Assert.IsType<ViewResult>(await ControllerFor(Admin).Create());
        var model = Assert.IsType<ApplicationFormViewModel>(result.Model);
        Assert.Equal(2, model.VendorOptions.Count());
        Assert.Equal("HR", Assert.Single(model.CategoryOptions).Text);
    }

    [Fact]
    public async Task Invalid_form_keeps_entered_values_and_reloads_options()
    {
        await Categories.CreateAsync("HR", Admin);
        var controller = ControllerFor(Admin);
        var form = ValidForm();
        form.Name = "";
        controller.ModelState.AddModelError("Name", "Enter the application name.");

        var result = Assert.IsType<ViewResult>(await controller.Create(form));
        var model = Assert.IsType<ApplicationFormViewModel>(result.Model);
        Assert.Equal("1.1.0", model.CurrVersion);
        Assert.Equal(2, model.VendorOptions.Count());
        Assert.Single(model.CategoryOptions);
        Assert.Equal(2, await Context.Applications.CountAsync());
    }

    [Fact]
    public async Task Vendor_post_cannot_change_application_owner_or_route_target()
    {
        var form = ValidForm();
        form.Id = 22;
        form.VendorId = 2;
        var result = await ControllerFor(VendorA).Edit(11, ApplicationEditViewModel.FromApplication(form.ToApplication()));

        Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(1, (await Applications.GetByIdAsync(11, Admin))!.VendorId);
        Assert.Equal("Staff portal", (await Applications.GetByIdAsync(11, Admin))!.Name);
        Assert.Equal("ATM", (await Applications.GetByIdAsync(22, Admin))!.Name);
    }

    [Fact]
    public async Task Vendor_cannot_open_or_submit_another_vendor_edit_page()
    {
        var controller = ControllerFor(VendorA);
        Assert.IsType<NotFoundResult>(await controller.Edit(22));
        Assert.IsType<NotFoundResult>(await controller.Edit(22, ApplicationEditViewModel.FromApplication(ValidForm().ToApplication())));
        Assert.Equal("ATM", (await Applications.GetByIdAsync(22, Admin))!.Name);
    }

    [Fact]
    public async Task Invalid_category_returns_form_with_error_and_options()
    {
        var controller = ControllerFor(Admin);
        var form = ValidForm();
        form.CategoryId = 999;

        var result = Assert.IsType<ViewResult>(await controller.Create(form));
        var model = Assert.IsType<ApplicationFormViewModel>(result.Model);
        Assert.False(controller.ModelState.IsValid);
        Assert.True(controller.ModelState.ContainsKey("CategoryId"));
        Assert.NotEmpty(model.VendorOptions);
        Assert.Equal(2, await Context.Applications.CountAsync());
    }
}
