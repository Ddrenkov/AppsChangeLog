using AppsChangeLog.Security;
using AppsChangeLog.Services;
using AppsChangeLog.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppsChangeLog.Controllers;

[Authorize(Roles = RoleNames.ApplicationEditors)]
public class ReleasesController : Controller
{
    private readonly IReleaseService releases;
    private readonly IApplicationService applications;

    public ReleasesController(IReleaseService releases, IApplicationService applications)
    {
        this.releases = releases;
        this.applications = applications;
    }

    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] int id)
    {
        var release = await releases.GetByIdAsync(id, User);
        if (release == null) return NotFound();
        return View(release);
    }

    [HttpGet]
    public async Task<IActionResult> Create([FromRoute] int id)
    {
        var application = await applications.GetByIdAsync(id, User);
        if (application == null) return NotFound();
        return View(new ReleaseFormViewModel
        {
            ApplicationId = id, ApplicationName = application.Name, ReleaseDate = DateTime.Today
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromRoute] int id, ReleaseFormViewModel model)
    {
        var application = await applications.GetByIdAsync(id, User);
        if (application == null) return NotFound();
        if (ModelState.IsValid)
        {
            var result = await releases.CreateAsync(id, model.ToRelease(), User);
            if (result.Status == ReleaseOperationStatus.Forbidden) return Forbid();
            if (result.Status == ReleaseOperationStatus.NotFound) return NotFound();
            if (result.Status == ReleaseOperationStatus.Success)
                return RedirectToAction(nameof(Details), new { id = result.ReleaseId });
            foreach (var error in result.Errors) ModelState.AddModelError(error.Key, error.Value);
        }

        model.ApplicationId = id;
        model.ApplicationName = application.Name;
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id)
    {
        var release = await releases.GetByIdAsync(id, User);
        if (release == null) return NotFound();
        return View(new ReleaseFormViewModel
        {
            Id = id, ApplicationId = release.ApplicationId, ApplicationName = release.Application.Name,
            VersionNumber = release.VersionNumber, ReleaseDate = release.ReleaseDate,
            ImportInstructions = release.ImportInstructions
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, ReleaseFormViewModel model)
    {
        var release = await releases.GetByIdAsync(id, User);
        if (release == null) return NotFound();
        if (ModelState.IsValid)
        {
            var result = await releases.UpdateAsync(id, model.ToRelease(), User);
            if (result.Status == ReleaseOperationStatus.Forbidden) return Forbid();
            if (result.Status == ReleaseOperationStatus.NotFound) return NotFound();
            if (result.Status == ReleaseOperationStatus.Success)
                return RedirectToAction(nameof(Details), new { id });
            foreach (var error in result.Errors) ModelState.AddModelError(error.Key, error.Value);
        }

        model.Id = id;
        model.ApplicationId = release.ApplicationId;
        model.ApplicationName = release.Application.Name;
        return View(model);
    }
}
