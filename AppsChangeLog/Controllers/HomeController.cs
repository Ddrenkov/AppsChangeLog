using System.Diagnostics;
using AppsChangeLog.Models;
using AppsChangeLog.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppsChangeLog.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly IApplicationService applicationService;

        public HomeController(
            IApplicationService applicationService)
        {
            this.applicationService = applicationService;
        }

        public async Task<IActionResult> Index()
        {
            var applications = await applicationService.GetVisibleAsync(User);
            if (applications == null)
            {
                return Forbid();
            }

            return View(applications);
        }

        [AllowAnonymous]
        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id
                    ?? HttpContext.TraceIdentifier
            });
        }
    }
}
