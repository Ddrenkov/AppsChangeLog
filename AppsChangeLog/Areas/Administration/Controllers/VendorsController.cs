using AppsChangeLog.Security;
using AppsChangeLog.Models;
using AppsChangeLog.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppsChangeLog.Areas.Administration.Controllers
{
    [Area("Administration")]
    [Authorize(Roles = RoleNames.Administrator)]
    public class VendorsController : Controller
    {
        private readonly IVendorService vendorService;

        public VendorsController(IVendorService vendorService)
        {
            this.vendorService = vendorService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var vendors = await vendorService.GetAllAsync(User);
            if (vendors == null)
            {
                return Forbid();
            }

            return View(vendors);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var vendor = await vendorService.GetByIdAsync(id, User);
            if (vendor == null)
            {
                return NotFound();
            }

            return View(vendor);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new Vendor());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Name,ContactEmail")] Vendor vendor)
        {
            if (ModelState.IsValid)
            {
                var result = await vendorService.CreateAsync(vendor, User);
                if (result.Status == VendorOperationStatus.Forbidden)
                {
                    return Forbid();
                }

                if (result.Status == VendorOperationStatus.Success)
                {
                    return RedirectToAction(nameof(Index));
                }

                AddErrors(result);
            }

            return View(vendor);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var vendor = await vendorService.GetByIdAsync(id, User);
            if (vendor == null)
            {
                return NotFound();
            }

            return View(vendor);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Name,ContactEmail")] Vendor vendor)
        {
            if (ModelState.IsValid)
            {
                var result = await vendorService.UpdateAsync(id, vendor, User);
                if (result.Status == VendorOperationStatus.NotFound)
                {
                    return NotFound();
                }

                if (result.Status == VendorOperationStatus.Forbidden)
                {
                    return Forbid();
                }

                if (result.Status == VendorOperationStatus.Success)
                {
                    return RedirectToAction(nameof(Index));
                }

                AddErrors(result);
            }
            else if (await vendorService.GetByIdAsync(id, User) == null)
            {
                return NotFound();
            }

            vendor.Id = id;
            return View(vendor);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var vendor = await vendorService.GetByIdAsync(id, User);
            if (vendor == null)
            {
                return NotFound();
            }

            return View(vendor);
        }

        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var result = await vendorService.DeleteAsync(id, User);
            if (result.Status == VendorOperationStatus.NotFound)
            {
                return NotFound();
            }

            if (result.Status == VendorOperationStatus.Forbidden)
            {
                return Forbid();
            }

            if (result.Status == VendorOperationStatus.Success)
            {
                return RedirectToAction(nameof(Index));
            }

            var vendor = await vendorService.GetByIdAsync(id, User);
            if (vendor == null)
            {
                return NotFound();
            }

            AddErrors(result);
            return View("Delete", vendor);
        }

        private void AddErrors(VendorOperationResult result)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(error.Key, error.Value);
            }
        }
    }
}
