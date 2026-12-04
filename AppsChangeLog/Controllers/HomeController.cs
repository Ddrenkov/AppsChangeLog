using AppsChangeLog.Security;
using AppsChangeLog.ViewModels;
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

        [AllowAnonymous]
        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            Response.StatusCode = StatusCodes.Status500InternalServerError;
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id
                    ?? HttpContext.TraceIdentifier
            });
        }
    }
}
