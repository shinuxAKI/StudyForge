using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using StudyForge.Web.Services;

namespace StudyForge.Web.Controllers;

public sealed class AssistantController(StudyForgeApiClient api) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        if (HttpContext.Session.GetString("AccessToken") is null)
            return RedirectToAction("Login", "Account");

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Chat(
        [FromForm] string message,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message))
            return BadRequest(new { success = false, message = "Please enter a question." });

        if (message.Length > 2000)
            return BadRequest(new { success = false, message = "Your question must be 2,000 characters or fewer." });

        var token = await GetAccessTokenAsync(ct);

        if (string.IsNullOrWhiteSpace(token))
            return Unauthorized(new { success = false, message = "Your session expired. Please log in again." });

        try
        {
            var result = await api.ChatWithAssistantAsync(token, message.Trim(), ct);

            if (result is null)
                return StatusCode(503, new { success = false, message = "The Assistant returned an empty response." });

            return Json(new
            {
                success = true,
                answer = result.Answer,
                sources = result.Sources
            });
        }
        catch (ApiRequestException ex)
        {
            return StatusCode(503, new { success = false, message = ex.Message });
        }
        catch (HttpRequestException)
        {
            return StatusCode(503, new { success = false, message = "The StudyForge API is unavailable. Please try again." });
        }
    }

    private async Task<string?> GetAccessTokenAsync(CancellationToken ct)
    {
        var session = HttpContext.Session;
        var token = session.GetString("AccessToken");

        if (string.IsNullOrWhiteSpace(token))
            return null;

        var expiryValue = session.GetString("AccessTokenExpiresAtUtc");

        if (DateTime.TryParse(
                expiryValue,
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out var expiry) &&
            expiry > DateTime.UtcNow.AddMinutes(1))
        {
            return token;
        }

        var refreshToken = session.GetString("RefreshToken");

        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            session.Clear();
            return null;
        }

        try
        {
            var refreshed = await api.RefreshAsync(refreshToken, ct);

            if (refreshed is null)
            {
                session.Clear();
                return null;
            }

            session.SetString("AccessToken", refreshed.AccessToken);
            session.SetString("RefreshToken", refreshed.RefreshToken);
            session.SetString("AccessTokenExpiresAtUtc", refreshed.AccessTokenExpiresAtUtc.ToString("O"));
            session.SetString("RefreshTokenExpiresAtUtc", refreshed.RefreshTokenExpiresAtUtc.ToString("O"));
            session.SetString("DisplayName", refreshed.DisplayName);
            session.SetString("Email", refreshed.Email);
            session.SetString("IsAdmin",
                refreshed.Roles.Contains("Admin", StringComparer.OrdinalIgnoreCase) ? "true" : "false");

            return refreshed.AccessToken;
        }
        catch (ApiRequestException)
        {
            session.Clear();
            return null;
        }
        catch (HttpRequestException)
        {
            return token;
        }
    }
}
