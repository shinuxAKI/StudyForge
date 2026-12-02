using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using StudyForge.Web.Services;

namespace StudyForge.Web.Controllers;

public sealed class AdminController(StudyForgeApiClient api) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var token = await GetAccessTokenAsync(ct);
        if (token is null) return RedirectToAction("Login", "Account");
        if (!string.Equals(HttpContext.Session.GetString("IsAdmin"), "true", StringComparison.OrdinalIgnoreCase))
            return RedirectToAction("Index", "Study");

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

    private async Task<string?> GetAccessTokenAsync(CancellationToken ct)
    {
        var session = HttpContext.Session;
        var token = session.GetString("AccessToken");
        if (string.IsNullOrWhiteSpace(token)) return null;
        if (DateTime.TryParse(session.GetString("AccessTokenExpiresAtUtc"), CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out var expiry) && expiry > DateTime.UtcNow.AddMinutes(1))
            return token;

        var refreshToken = session.GetString("RefreshToken");
        if (string.IsNullOrWhiteSpace(refreshToken)) { session.Clear(); return null; }
        try
        {
            var refreshed = await api.RefreshAsync(refreshToken, ct);
            if (refreshed is null) { session.Clear(); return null; }
            session.SetString("AccessToken", refreshed.AccessToken);
            session.SetString("RefreshToken", refreshed.RefreshToken);
            session.SetString("AccessTokenExpiresAtUtc", refreshed.AccessTokenExpiresAtUtc.ToString("O"));
            session.SetString("RefreshTokenExpiresAtUtc", refreshed.RefreshTokenExpiresAtUtc.ToString("O"));
            session.SetString("IsAdmin", refreshed.Roles.Contains("Admin", StringComparer.OrdinalIgnoreCase) ? "true" : "false");
            return refreshed.AccessToken;
        }
        catch (ApiRequestException) { session.Clear(); return null; }
        catch (HttpRequestException) { return token; }
    }

}
