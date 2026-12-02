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

    public async Task<IActionResult> Dashboard(CancellationToken ct)
    {
        var token = HttpContext.Session.GetString("AccessToken");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Account");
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
    public async Task<IActionResult> CreateQuestionSet(string title, string prompt, int questionType, string? optionA, string? optionB, string? optionC, string? optionD, int correctOption, string? correctAnswer, string? explanation, string difficulty = "Medium", int trueFalseAnswer = 0, CancellationToken ct = default)
    {
        var token = HttpContext.Session.GetString("AccessToken");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Account");
        var options = new List<string>();
        var answer = correctAnswer?.Trim() ?? "";
        if (questionType == 1)
        {
            options = new[] { optionA, optionB, optionC, optionD }.Select(value => value?.Trim() ?? "").ToList();
            if (options.Any(string.IsNullOrWhiteSpace) || options.Any(option => option.Length > 300) || correctOption is < 0 or > 3)
            {
                TempData["Error"] = "Multiple-choice questions need four options and one correct answer.";
                return View();
            }
            answer = options[correctOption];
        }
        else if (questionType == 2)
        {
            options = ["True", "False"];
            if (trueFalseAnswer is < 0 or > 1)
            {
                TempData["Error"] = "Choose True or False as the correct answer.";
                return View();
            }
            correctOption = trueFalseAnswer;
            answer = options[correctOption];
        }
        else if (questionType is not (3 or 4) || string.IsNullOrWhiteSpace(answer) || answer.Length > 1000)
        {
            TempData["Error"] = "Enter a valid correct answer for this question type.";
            return View();
        }

        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 160 ||
            string.IsNullOrWhiteSpace(prompt) || prompt.Trim().Length > 1000 ||
            !new[] { 1, 2, 3, 4 }.Contains(questionType) ||
            !new[] { "Easy", "Medium", "Hard" }.Contains(difficulty))
        {
            TempData["Error"] = "Complete the set title, question, answer, and difficulty.";
            return View();
        }
        try
        {
            await api.CreateQuestionSetAsync(token, title.Trim(), prompt.Trim(), questionType, answer, options, correctOption, explanation, difficulty, ct);
            TempData["Success"] = "Your practice set has been created.";
            return RedirectToAction(nameof(QuestionSets));
        }
        catch (HttpRequestException) { ViewBag.Error = "Could not save the question set. Check the API connection."; return View(); }
        catch (ApiRequestException ex) { ViewBag.Error = ex.Message; return View(); }
    }

    public async Task<IActionResult> QuestionSets(CancellationToken ct)
    {
        var token = HttpContext.Session.GetString("AccessToken");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Account");
        try { return View(await api.GetQuestionSetsAsync(token, ct)); }
        catch (HttpRequestException) { ViewBag.Error = "Could not reach the StudyForge API."; return View(Array.Empty<QuestionSetSummary>()); }
        catch (ApiRequestException) { HttpContext.Session.Clear(); return RedirectToAction("Login", "Account"); }
    }

    public async Task<IActionResult> TakeTest(Guid id, CancellationToken ct)
    {
        var token = HttpContext.Session.GetString("AccessToken");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Account");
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
        var token = HttpContext.Session.GetString("AccessToken");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Account");
        try
        {
            await api.SubmitTestAsync(token, attemptId, answers, ct);
            return RedirectToAction(nameof(Results), new { id = attemptId });
        }
        catch (HttpRequestException) { TempData["Error"] = "Could not submit your test. Check the API connection."; return RedirectToAction(nameof(QuestionSets)); }
        catch (ApiRequestException) { HttpContext.Session.Clear(); return RedirectToAction("Login", "Account"); }
    }

    public async Task<IActionResult> Results(Guid id, CancellationToken ct)
    {
        var token = HttpContext.Session.GetString("AccessToken");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Account");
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
        var token = HttpContext.Session.GetString("AccessToken");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Account");
        try { return View(await api.GetFlashcardsAsync(token, true, ct) ?? new FlashcardListResponse(0, [])); }
        catch (HttpRequestException) { ViewBag.Error = "Could not reach the StudyForge API."; return View(new FlashcardListResponse(0, [])); }
        catch (ApiRequestException) { HttpContext.Session.Clear(); return RedirectToAction("Login", "Account"); }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewFlashcard(Guid id, string rating, CancellationToken ct)
    {
        var token = HttpContext.Session.GetString("AccessToken");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Account");
        try { await api.ReviewFlashcardAsync(token, id, rating, ct); }
        catch (HttpRequestException) { TempData["Error"] = "Could not save your flashcard review."; }
        catch (ApiRequestException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Flashcards));
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateQuestions(Guid materialId, Guid subjectId, int count = 5, CancellationToken ct = default)
    {
        var token = HttpContext.Session.GetString("AccessToken");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Account");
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

}
