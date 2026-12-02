using AppsChangeLog.Security;
using AppsChangeLog.Services;
using AppsChangeLog.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppsChangeLog.Controllers;

[Authorize(Roles = RoleNames.ApplicationEditors)]
public class ReleaseChangesController : Controller
{
    private readonly IReleaseChangeService changes;
    private readonly IReleaseService releases;

    public ReleaseChangesController(IReleaseChangeService changes, IReleaseService releases)
    {
        this.changes = changes;
        this.releases = releases;
    }

    [HttpGet]
    public async Task<IActionResult> Create([FromRoute] int id)
    {
        var release = await releases.GetByIdAsync(id, User);
        if (release == null) return NotFound();
        return View(new ReleaseChangeFormViewModel { ReleaseId = id, VersionNumber = release.VersionNumber });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromRoute] int id, ReleaseChangeFormViewModel model)
    {
        var release = await releases.GetByIdAsync(id, User);
        if (release == null) return NotFound();
        if (ModelState.IsValid)
        {
            var result = await changes.CreateAsync(id, model.ToChange(), User);
            if (result.Status == ReleaseChangeOperationStatus.Forbidden) return Forbid();
            if (result.Status == ReleaseChangeOperationStatus.NotFound) return NotFound();
            if (result.Status == ReleaseChangeOperationStatus.Success)
                return RedirectToAction("Details", "Releases", new { id = result.ReleaseId });
            AddErrors(result);
        }

        model.ReleaseId = id;
        model.VersionNumber = release.VersionNumber;
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id)
    {
        var change = await changes.GetByIdAsync(id, User);
        if (change == null) return NotFound();
        return View(new ReleaseChangeFormViewModel
        {
            Id = id, ReleaseId = change.ReleaseId, VersionNumber = change.Release.VersionNumber,
            Title = change.Title, Description = change.Description, Type = change.Type
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, ReleaseChangeFormViewModel model)
    {
        var change = await changes.GetByIdAsync(id, User);
        if (change == null) return NotFound();
        if (ModelState.IsValid)
        {
            var result = await changes.UpdateAsync(id, model.ToChange(), User);
            if (result.Status == ReleaseChangeOperationStatus.Forbidden) return Forbid();
            if (result.Status == ReleaseChangeOperationStatus.NotFound) return NotFound();
            if (result.Status == ReleaseChangeOperationStatus.Success)
                return RedirectToAction("Details", "Releases", new { id = result.ReleaseId });
            AddErrors(result);
        }

        model.Id = id;
        model.ReleaseId = change.ReleaseId;
        model.VersionNumber = change.Release.VersionNumber;
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        var change = await changes.GetByIdAsync(id, User);
        if (change == null) return NotFound();
        return View(change);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int id)
    {
        var result = await changes.DeleteAsync(id, User);
        if (result.Status == ReleaseChangeOperationStatus.Forbidden) return Forbid();
        if (result.Status == ReleaseChangeOperationStatus.NotFound) return NotFound();
        return RedirectToAction("Details", "Releases", new { id = result.ReleaseId });
    }

    private void AddErrors(ReleaseChangeOperationResult result)
    {
        foreach (var error in result.Errors) ModelState.AddModelError(error.Key, error.Value);
    }
}
