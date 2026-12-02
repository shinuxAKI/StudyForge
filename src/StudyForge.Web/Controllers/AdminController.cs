using Microsoft.AspNetCore.Mvc;
using StudyForge.Web.Services;

namespace StudyForge.Web.Controllers;

public sealed class AdminController(StudyForgeApiClient api) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        if (HttpContext.Session.GetString("AccessToken") is not { Length: > 0 } token)
            return RedirectToAction("Login", "Account");
        if (!string.Equals(HttpContext.Session.GetString("IsAdmin"), "true", StringComparison.OrdinalIgnoreCase))
            return Forbid();

        try
        {
            ViewBag.DisplayName = HttpContext.Session.GetString("DisplayName") ?? "Administrator";
            var overview = await api.GetAdminOverviewAsync(token, ct);
            return View(overview ?? new AdminOverviewSummary(0, 0, 0, 0, 0, 0));
        }
        catch (HttpRequestException)
        {
            ViewBag.Error = "Could not load the administrator overview. Check the API connection and administrator role.";
            return View(new AdminOverviewSummary(0, 0, 0, 0, 0, 0));
        }
    }
}
