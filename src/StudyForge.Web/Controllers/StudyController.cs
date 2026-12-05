
using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using StudyForge.Web.Services;

namespace StudyForge.Web.Controllers;

public sealed class StudyController(StudyForgeApiClient api) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var token = await GetAccessTokenAsync(ct);
        if (token is null) return RedirectToAction("Login", "Account");
        ViewBag.DisplayName = HttpContext.Session.GetString("DisplayName") ?? "Student";
        try { return View(await api.GetSubjectsAsync(token, ct)); }
        catch (HttpRequestException) { ViewBag.Error = "Could not reach the StudyForge API."; return View(Array.Empty<SubjectSummary>()); }
        catch (ApiRequestException) { HttpContext.Session.Clear(); return RedirectToAction("Login", "Account"); }
    }

    public async Task<IActionResult> Subject(Guid id, CancellationToken ct)
    {
        var token = await GetAccessTokenAsync(ct);
        if (token is null) return RedirectToAction("Login", "Account");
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
        var token = await GetAccessTokenAsync(ct);
        if (token is null) return RedirectToAction("Login", "Account");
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
        var token = await GetAccessTokenAsync(ct);
        if (token is null) return RedirectToAction("Login", "Account");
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
        var token = await GetAccessTokenAsync(ct);
        if (token is null) return RedirectToAction("Login", "Account");
        try { await api.DeleteMaterialAsync(token, id, ct); }
        catch (HttpRequestException) { TempData["Error"] = "Could not delete the material. Check the API connection."; }
        catch (ApiRequestException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Subject), new { id = subjectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateSubject(Guid id, string name, string? description, CancellationToken ct)
    {
        var token = await GetAccessTokenAsync(ct);
        if (token is null) return RedirectToAction("Login", "Account");
        if (id == Guid.Empty || string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100)
        {
            TempData["Error"] = "Enter a subject name up to 100 characters.";
            return RedirectToAction(nameof(Subject), new { id });
        }
        try { await api.UpdateSubjectAsync(token, id, name.Trim(), description, ct); TempData["Success"] = "Subject details updated."; }
        catch (HttpRequestException) { TempData["Error"] = "Could not update this subject. Check the API connection."; }
        catch (ApiRequestException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Subject), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSubject(Guid id, CancellationToken ct)
    {
        var token = await GetAccessTokenAsync(ct);
        if (token is null) return RedirectToAction("Login", "Account");
        try { await api.DeleteSubjectAsync(token, id, ct); TempData["Success"] = "Subject and its study materials were deleted."; }
        catch (HttpRequestException) { TempData["Error"] = "Could not delete this subject. Check the API connection."; return RedirectToAction(nameof(Subject), new { id }); }
        catch (ApiRequestException ex) { TempData["Error"] = ex.Message; return RedirectToAction(nameof(Subject), new { id }); }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteQuestionSet(Guid id, CancellationToken ct)
    {
        var token = await GetAccessTokenAsync(ct);
        if (token is null) return RedirectToAction("Login", "Account");
        try { await api.DeleteQuestionSetAsync(token, id, ct); TempData["Success"] = "Question set deleted."; }
        catch (HttpRequestException) { TempData["Error"] = "Could not delete this question set."; }
        catch (ApiRequestException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(QuestionSets));
    }

    public async Task<IActionResult> Dashboard(CancellationToken ct)
    {
        var token = await GetAccessTokenAsync(ct);
        if (token is null) return RedirectToAction("Login", "Account");
        try { return View(await api.GetDashboardAsync(token, ct) ?? new DashboardSummary(0, 0, 0, 0, 0, 0, 0, [])); }
        catch (HttpRequestException) { ViewBag.Error = "Could not reach the StudyForge API."; return View(new DashboardSummary(0, 0, 0, 0, 0, 0, 0, [])); }
        catch (ApiRequestException) { HttpContext.Session.Clear(); return RedirectToAction("Login", "Account"); }
    }

    [HttpGet]
    public IActionResult CreateQuestionSet()
    {
        if (string.IsNullOrWhiteSpace(HttpContext.Session.GetString("AccessToken")))
            return RedirectToAction("Login", "Account");
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateQuestionSet(string title, string questionsJson, CancellationToken ct = default)
    {
        var token = await GetAccessTokenAsync(ct);
        if (token is null) return RedirectToAction("Login", "Account");
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 160 || string.IsNullOrWhiteSpace(questionsJson))
        {
            ViewBag.Error = "Enter a set title and at least one question.";
            return View();
        }

        List<ManualQuestionDraft>? drafts;
        try
        {
            drafts = JsonSerializer.Deserialize<List<ManualQuestionDraft>>(
                questionsJson, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        }
        catch (JsonException)
        {
            ViewBag.Error = "The question data could not be read. Please check the questions and try again.";
            return View();
        }

        if (drafts is null || drafts.Count is < 1 or > 100)
        {
            ViewBag.Error = "A practice set must contain between 1 and 100 questions.";
            return View();
        }

        var questions = new List<ManualQuestionInput>();
        for (var index = 0; index < drafts.Count; index++)
        {
            var draft = drafts[index];
            var options = draft.Options ?? [];
            if (string.IsNullOrWhiteSpace(draft.Prompt) || draft.Prompt.Trim().Length > 1000 ||
                string.IsNullOrWhiteSpace(draft.CorrectAnswer) || draft.CorrectAnswer.Trim().Length > 1000 ||
                !new[] { 1, 2, 3, 4 }.Contains(draft.Type) ||
                !new[] { "Easy", "Medium", "Hard" }.Contains(draft.Difficulty))
            {
                ViewBag.Error = $"Question {index + 1} is missing a valid prompt, answer, type, or difficulty.";
                return View();
            }

            if (draft.Type is 1 or 2)
            {
                var expectedOptionCountValid = draft.Type == 1 ? options.Count is >= 2 and <= 6 : options.Count == 2;
                if (!expectedOptionCountValid || options.Count(option => option.IsCorrect) != 1 ||
                    options.Any(option => string.IsNullOrWhiteSpace(option.Text) || option.Text.Trim().Length > 300))
                {
                    ViewBag.Error = $"Question {index + 1} needs valid options and exactly one correct option.";
                    return View();
                }
                var selectedAnswer = options.Single(option => option.IsCorrect).Text.Trim();
                if (!string.Equals(selectedAnswer, draft.CorrectAnswer.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    ViewBag.Error = $"Question {index + 1} has a correct answer that does not match its correct option.";
                    return View();
                }
            }
            else if (options.Count != 0)
            {
                ViewBag.Error = $"Question {index + 1} must not contain answer options.";
                return View();
            }

            questions.Add(new ManualQuestionInput(draft.Type, draft.Prompt.Trim(), draft.CorrectAnswer.Trim(),
                draft.Explanation?.Trim(), draft.Difficulty, index,
                options.Select(option => new ManualQuestionOptionInput(option.Text.Trim(), option.IsCorrect)).ToList()));
        }

        try
        {
            await api.CreateQuestionSetAsync(token, title.Trim(), questions, ct);
            TempData["Success"] = $"Your practice set with {questions.Count} question(s) has been created.";
            return RedirectToAction(nameof(QuestionSets));
        }
        catch (HttpRequestException) { ViewBag.Error = "Could not save the question set. Check the API connection."; return View(); }
        catch (ApiRequestException ex) { ViewBag.Error = ex.Message; return View(); }
    }

    public async Task<IActionResult> QuestionSets(CancellationToken ct)
    {
        var token = await GetAccessTokenAsync(ct);
        if (token is null) return RedirectToAction("Login", "Account");
        try { return View(await api.GetQuestionSetsAsync(token, ct)); }
        catch (HttpRequestException) { ViewBag.Error = "Could not reach the StudyForge API."; return View(Array.Empty<QuestionSetSummary>()); }
        catch (ApiRequestException) { HttpContext.Session.Clear(); return RedirectToAction("Login", "Account"); }
    }

    public async Task<IActionResult> TakeTest(Guid id, CancellationToken ct)
    {
        var token = await GetAccessTokenAsync(ct);
        if (token is null) return RedirectToAction("Login", "Account");
        try
        {
            var test = await api.StartTestAsync(token, id, ct);
            return test is null ? NotFound() : View(test);
        }
        catch (HttpRequestException) { TempData["Error"] = "Could not start this test. Check the API connection."; return RedirectToAction(nameof(QuestionSets)); }
        catch (ApiRequestException) { HttpContext.Session.Clear(); return RedirectToAction("Login", "Account"); }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitTest(Guid attemptId, List<TestAnswerInput> answers, CancellationToken ct)
    {
        var token = await GetAccessTokenAsync(ct);
        if (token is null) return RedirectToAction("Login", "Account");

        try
        {
            await api.SubmitTestAsync(token, attemptId, answers, ct);
            return RedirectToAction(nameof(Results), new { id = attemptId });
        }
        catch (HttpRequestException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(QuestionSets));
        }
        catch (ApiRequestException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
    }

    public async Task<IActionResult> Results(Guid id, CancellationToken ct)
    {
        var token = await GetAccessTokenAsync(ct);
        if (token is null) return RedirectToAction("Login", "Account");
        try
        {
            var result = await api.GetTestResultsAsync(token, id, ct);
            return result is null ? NotFound() : View(result);
        }
        catch (HttpRequestException) { TempData["Error"] = "Could not load test results."; return RedirectToAction(nameof(Dashboard)); }
        catch (ApiRequestException) { HttpContext.Session.Clear(); return RedirectToAction("Login", "Account"); }
    }

    public async Task<IActionResult> Flashcards(CancellationToken ct)
    {
        var token = await GetAccessTokenAsync(ct);
        if (token is null) return RedirectToAction("Login", "Account");
        try { return View(await api.GetFlashcardsAsync(token, true, ct) ?? new FlashcardListResponse(0, [])); }
        catch (HttpRequestException) { ViewBag.Error = "Could not reach the StudyForge API."; return View(new FlashcardListResponse(0, [])); }
        catch (ApiRequestException) { HttpContext.Session.Clear(); return RedirectToAction("Login", "Account"); }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewFlashcard(Guid id, string rating, CancellationToken ct)
    {
        var token = await GetAccessTokenAsync(ct);
        if (token is null) return RedirectToAction("Login", "Account");
        try { await api.ReviewFlashcardAsync(token, id, rating, ct); }
        catch (HttpRequestException) { TempData["Error"] = "Could not save your flashcard review."; }
        catch (ApiRequestException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Flashcards));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateQuestions(Guid materialId, Guid subjectId, int count = 5, CancellationToken ct = default)
    {
        var token = await GetAccessTokenAsync(ct);
        if (token is null) return RedirectToAction("Login", "Account");
        if (materialId == Guid.Empty || count is < 1 or > 20)
        {
            TempData["Error"] = "Choose a valid study material and a question count between 1 and 20.";
            return RedirectToAction(nameof(Subject), new { id = subjectId });
        }
        try
        {
            await api.GenerateQuestionsAsync(token, materialId, count, ct);
            TempData["Success"] = "Your AI practice set was created. Open Practice to start learning.";
            return RedirectToAction(nameof(QuestionSets));
        }
        catch (HttpRequestException) { TempData["Error"] = "AI generation is unavailable. Check the API and AI provider configuration."; }
        catch (ApiRequestException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Subject), new { id = subjectId });
    }

    private async Task<string?> GetAccessTokenAsync(CancellationToken ct)
    {
        var session = HttpContext.Session;
        var token = session.GetString("AccessToken");
        if (string.IsNullOrWhiteSpace(token)) return null;

        var expiryValue = session.GetString("AccessTokenExpiresAtUtc");
        if (DateTime.TryParse(expiryValue, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var expiry) &&
            expiry > DateTime.UtcNow.AddMinutes(1))
            return token;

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
            session.SetString("IsAdmin", refreshed.Roles.Contains("Admin", StringComparer.OrdinalIgnoreCase) ? "true" : "false");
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

public sealed class ManualQuestionDraft
{
    public int Type { get; set; }
    public string Prompt { get; set; } = string.Empty;
    public string CorrectAnswer { get; set; } = string.Empty;
    public string? Explanation { get; set; }
    public string Difficulty { get; set; } = "Medium";
    public List<ManualQuestionOptionDraft>? Options { get; set; } = [];
}

public sealed class ManualQuestionOptionDraft
{
    public string Text { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
}
