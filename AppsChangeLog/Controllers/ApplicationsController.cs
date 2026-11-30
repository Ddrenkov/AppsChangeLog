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

        public ApplicationsController(IApplicationService applicationService, ICategoryService categoryService)
        {
            this.applicationService = applicationService;
            this.categoryService = categoryService;
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Index()
        {
            var applications = await applicationService.GetVisibleAsync(User);
            if (applications == null)
            {
                return Forbid();
            }

            return View(applications);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var application = await applicationService.GetByIdAsync(id, User);
            if (application == null)
            {
                return NotFound();
            }

            return View(application);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            var model = new ApplicationFormViewModel { ReleaseDate = DateTime.Today };
            await LoadOptionsAsync(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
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
        [Authorize(Roles = "Admin,Vendor")]
        public async Task<IActionResult> Edit(int id)
        {
            var application = await applicationService.GetByIdAsync(id, User);
            if (application == null)
            {
                return NotFound();
            }

            var model = ApplicationFormViewModel.FromApplication(application);
            await LoadOptionsAsync(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Vendor")]
        public async Task<IActionResult> Edit(
            int id,
            ApplicationFormViewModel application)
        {
            var existingApplication = await applicationService.GetByIdAsync(id, User);
            if (existingApplication == null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Admin"))
            {
                application.VendorId = existingApplication.VendorId;
                ModelState.Remove(nameof(ApplicationFormViewModel.VendorId));
            }

            if (ModelState.IsValid)
            {
                var result = await applicationService.UpdateAsync(id, application.ToApplication(), User);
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
        [Authorize(Roles = "Admin")]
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
        [Authorize(Roles = "Admin")]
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

        private void AddErrors(ApplicationOperationResult result)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(error.Key, error.Value);
            }
        }
    }
}
