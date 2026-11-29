using AppsChangeLog.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using AppEntity = AppsChangeLog.Models.Application;

namespace AppsChangeLog.Controllers
{
    [Authorize]
    public class ApplicationsController : Controller
    {
        private readonly IApplicationService applicationService;

        public ApplicationsController(IApplicationService applicationService)
        {
            this.applicationService = applicationService;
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
            await LoadVendorsAsync();
            return View(new AppEntity { ReleaseDate = DateTime.Today });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(
            [Bind("Name,WhatWasChanged,CurrVersion,InstructionsForImport,ReleaseDate,VendorId")]
            AppEntity application)
        {
            ModelState.Remove(nameof(AppEntity.Vendor));

            if (ModelState.IsValid)
            {
                var result = await applicationService.CreateAsync(application, User);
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

            await LoadVendorsAsync(application.VendorId);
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

            await LoadVendorsAsync(application.VendorId);
            return View(application);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Vendor")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Name,WhatWasChanged,CurrVersion,InstructionsForImport,ReleaseDate,VendorId")]
            AppEntity application)
        {
            var existingApplication = await applicationService.GetByIdAsync(id, User);
            if (existingApplication == null)
            {
                return NotFound();
            }

            ModelState.Remove(nameof(AppEntity.Vendor));
            if (!User.IsInRole("Admin"))
            {
                application.VendorId = existingApplication.VendorId;
                ModelState.Remove(nameof(AppEntity.VendorId));
            }

            if (ModelState.IsValid)
            {
                var result = await applicationService.UpdateAsync(id, application, User);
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
            await LoadVendorsAsync(application.VendorId);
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

        private async Task LoadVendorsAsync(int? selectedId = null)
        {
            var vendors = await applicationService.GetVendorsAsync(User);
            ViewBag.Vendors = new SelectList(vendors, "Id", "Name", selectedId);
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
