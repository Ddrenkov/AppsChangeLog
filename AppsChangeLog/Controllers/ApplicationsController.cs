using AppsChangeLog.Security;
using AppsChangeLog.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using AppsChangeLog.ViewModels;

namespace AppsChangeLog.Controllers
{
    [Authorize]
    public class ApplicationsController : Controller
    {
        private readonly IApplicationService applicationService;
        private readonly ICategoryService categoryService;
        private readonly IReleaseService releaseService;

        public ApplicationsController(IApplicationService applicationService,
            ICategoryService categoryService, IReleaseService releaseService)
        {
            this.applicationService = applicationService;
            this.categoryService = categoryService;
            this.releaseService = releaseService;
        }

        [HttpGet]
        [Authorize(Roles = RoleNames.Administrator)]
        public async Task<IActionResult> Index([FromQuery] ApplicationListViewModel model)
        {
            var result = await applicationService.SearchAsync(model.ToSearchOptions(), User);
            if (result == null)
            {
                return Forbid();
            }

            model.SetResult(result, User.IsInRole(RoleNames.Administrator));
            return View(model);
        }

        [HttpGet]
        [Authorize(Roles = RoleNames.ApplicationEditors)]
        public async Task<IActionResult> My([FromQuery] ApplicationListViewModel model)
        {
            var result = await applicationService.SearchAsync(model.ToSearchOptions(), User);
            if (result == null) return Forbid();
            model.SetResult(result, User.IsInRole(RoleNames.Administrator));
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var application = await applicationService.GetByIdAsync(id, User);
            if (application == null)
            {
                return NotFound();
            }

            var releases = await releaseService.GetByApplicationAsync(id, User);
            if (releases == null) return NotFound();
            return View(new ApplicationDetailsViewModel { Application = application, Releases = releases });
        }

        [HttpGet]
        [Authorize(Roles = RoleNames.Administrator)]
        public async Task<IActionResult> Create()
        {
            var model = new ApplicationFormViewModel { ReleaseDate = DateTime.Today };
            await LoadOptionsAsync(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = RoleNames.Administrator)]
        public async Task<IActionResult> Create(
            ApplicationFormViewModel application)
        {

            if (ModelState.IsValid)
            {
                var result = await applicationService.CreateAsync(application.ToApplication(), User);
                if (result.Status == ApplicationOperationStatus.Forbidden)
                {
                    return Forbid();
                }

                if (result.Status == ApplicationOperationStatus.Success)
                {
                    return RedirectToAction(nameof(Index));
                }

                AddErrors(result);
            }

            await LoadOptionsAsync(application);
            return View(application);
        }

        [HttpGet]
        [Authorize(Roles = RoleNames.ApplicationEditors)]
        public async Task<IActionResult> Edit(int id)
        {
            var application = await applicationService.GetByIdAsync(id, User);
            if (application == null)
            {
                return NotFound();
            }

            var model = ApplicationEditViewModel.FromApplication(application);
            await LoadOptionsAsync(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = RoleNames.ApplicationEditors)]
        public async Task<IActionResult> Edit(
            [FromRoute] int id,
            ApplicationEditViewModel application)
        {
            var existingApplication = await applicationService.GetByIdAsync(id, User);
            if (existingApplication == null)
            {
                return NotFound();
            }

            if (!User.IsInRole(RoleNames.Administrator))
            {
                application.VendorId = existingApplication.VendorId;
                ModelState.Remove(nameof(ApplicationEditViewModel.VendorId));
            }

            if (ModelState.IsValid)
            {
                var result = await applicationService.UpdateAsync(id, application.ToApplication(existingApplication), User);
                if (result.Status == ApplicationOperationStatus.NotFound)
                {
                    return NotFound();
                }

                if (result.Status == ApplicationOperationStatus.Forbidden)
                {
                    return Forbid();
                }

                if (result.Status == ApplicationOperationStatus.Success)
                {
                    return RedirectToAction(nameof(Details), new { id });
                }

                AddErrors(result);
            }

            application.Id = id;
            await LoadOptionsAsync(application);
            return View(application);
        }

        [HttpGet]
        [Authorize(Roles = RoleNames.Administrator)]
        public async Task<IActionResult> Delete(int id)
        {
            var application = await applicationService.GetByIdAsync(id, User);
            if (application == null)
            {
                return NotFound();
            }

            return View(application);
        }

        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = RoleNames.Administrator)]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var result = await applicationService.DeleteAsync(id, User);
            if (result.Status == ApplicationOperationStatus.NotFound)
            {
                return NotFound();
            }

            if (result.Status == ApplicationOperationStatus.Forbidden)
            {
                return Forbid();
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task LoadOptionsAsync(ApplicationFormViewModel model)
        {
            var vendors = await applicationService.GetVendorsAsync(User);
            var categories = await categoryService.GetOptionsAsync(User);
            model.VendorOptions = new SelectList(vendors, "Id", "Name", model.VendorId);
            model.CategoryOptions = new SelectList(categories, "Id", "Name", model.CategoryId);
        }

        private async Task LoadOptionsAsync(ApplicationEditViewModel model)
        {
            var vendors = await applicationService.GetVendorsAsync(User);
            var categories = await categoryService.GetOptionsAsync(User);
            model.VendorOptions = new SelectList(vendors, "Id", "Name", model.VendorId);
            model.CategoryOptions = new SelectList(categories, "Id", "Name", model.CategoryId);
        }

        private void AddErrors(ApplicationOperationResult result)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(error.Key, error.Value);
            }
        }
    }
}
