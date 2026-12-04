using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppsChangeLog.Controllers;

[AllowAnonymous]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class ErrorsController : Controller
{
    public IActionResult Status(int id)
    {
        var status = id is >= 400 and <= 599 ? id : 404;
        Response.StatusCode = status;
        return status == 404 ? View("NotFound") : View("Status", status);
    }
}
