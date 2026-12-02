using Microsoft.AspNetCore.Mvc;
using StudyForge.Web.Services;

namespace StudyForge.Web.Controllers;

public sealed class StudyController(StudyForgeApiClient api) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var token = HttpContext.Session.GetString("AccessToken");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Account");
        ViewBag.DisplayName = HttpContext.Session.GetString("DisplayName") ?? "Student";
        try { return View(await api.GetSubjectsAsync(token, ct)); }
        catch (HttpRequestException) { ViewBag.Error = "Could not reach the StudyForge API."; return View(Array.Empty<SubjectSummary>()); }
        catch (ApiRequestException) { HttpContext.Session.Clear(); return RedirectToAction("Login", "Account"); }
    }

    public async Task<IActionResult> Subject(Guid id, CancellationToken ct)
    {
        var token = HttpContext.Session.GetString("AccessToken");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Account");
        if (id == Guid.Empty) return NotFound();

        try
        {
            var subjects = await api.GetSubjectsAsync(token, ct);
            var subject = subjects.FirstOrDefault(x => x.Id == id);
            if (subject is null) return NotFound();

            ViewBag.Subject = subject;
            ViewBag.DisplayName = HttpContext.Session.GetString("DisplayName") ?? "Student";
            return View(await api.GetMaterialsAsync(token, id, ct));
        }
        catch (HttpRequestException)
        {
            TempData["Error"] = "Could not load this subject. Check that the StudyForge API is running.";
            return RedirectToAction(nameof(Index));
        }
        catch (ApiRequestException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSubject(string name, string? description, CancellationToken ct)
    {
        var token = HttpContext.Session.GetString("AccessToken");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Account");
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100)
        {
            TempData["Error"] = "Enter a subject name up to 100 characters.";
            return RedirectToAction(nameof(Index));
        }
        try { await api.CreateSubjectAsync(token, name.Trim(), description, ct); }
        catch (HttpRequestException) { TempData["Error"] = "StudyForge API is unavailable."; }
        catch (ApiRequestException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateMaterial(Guid subjectId, string title, string content, CancellationToken ct)
    {
        var token = HttpContext.Session.GetString("AccessToken");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Account");
        if (subjectId == Guid.Empty || string.IsNullOrWhiteSpace(title) || title.Trim().Length > 160 ||
            string.IsNullOrWhiteSpace(content) || content.Length > 100000)
        {
            TempData["Error"] = "Enter a title (up to 160 characters) and study content (up to 100,000 characters).";
            return RedirectToAction(nameof(Subject), new { id = subjectId });
        }

        try { await api.CreateMaterialAsync(token, subjectId, title.Trim(), content.Trim(), ct); }
        catch (HttpRequestException) { TempData["Error"] = "StudyForge API is unavailable."; }
        catch (ApiRequestException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Subject), new { id = subjectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMaterial(Guid id, Guid subjectId, CancellationToken ct)
    {
        var token = HttpContext.Session.GetString("AccessToken");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Account");
        try { await api.DeleteMaterialAsync(token, id, ct); }
        catch (HttpRequestException) { TempData["Error"] = "Could not delete the material. Check the API connection."; }
        catch (ApiRequestException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Subject), new { id = subjectId });
    }
}
