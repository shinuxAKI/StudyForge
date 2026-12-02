using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace StudyForge.Web.Services;

public sealed class StudyForgeApiClient(HttpClient httpClient)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<ApiHealthResponse?> GetHealthAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<ApiHealthResponse>("api/health", cancellationToken);

    public Task<ApiAuthResponse?> LoginAsync(string email, string password, CancellationToken ct = default) =>
        SendAuthAsync("api/auth/login", new { email, password }, ct);

    public Task<ApiAuthResponse?> RegisterAsync(string displayName, string email, string password, CancellationToken ct = default) =>
        SendAuthAsync("api/auth/register", new { displayName, email, password }, ct);

    public Task<ApiAuthResponse?> RefreshAsync(string refreshToken, CancellationToken ct = default) =>
        SendAuthAsync("api/auth/refresh", new { refreshToken }, ct);

    public async Task LogoutAsync(string refreshToken, CancellationToken ct = default)
    {
        using var response = await httpClient.PostAsJsonAsync("api/auth/logout", new { refreshToken }, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task<IReadOnlyList<SubjectSummary>> GetSubjectsAsync(string accessToken, CancellationToken ct = default)
    {
        using var request = Authorized(HttpMethod.Get, "api/subjects", accessToken);
        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<SubjectSummary>>(JsonOptions, ct) ?? [];
    }

    public async Task CreateSubjectAsync(string accessToken, string name, string? description, CancellationToken ct = default)
    {
        using var request = Authorized(HttpMethod.Post, "api/subjects", accessToken);
        request.Content = JsonContent.Create(new { name, description });
        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task<IReadOnlyList<StudyMaterialSummary>> GetMaterialsAsync(string accessToken, Guid subjectId, CancellationToken ct = default)
    {
        using var request = Authorized(HttpMethod.Get, $"api/subjects/{subjectId}/materials", accessToken);
        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<StudyMaterialSummary>>(JsonOptions, ct) ?? [];
    }

    public async Task CreateMaterialAsync(string accessToken, Guid subjectId, string title, string content, CancellationToken ct = default)
    {
        using var request = Authorized(HttpMethod.Post, $"api/subjects/{subjectId}/materials", accessToken);
        request.Content = JsonContent.Create(new { title, content });
        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task DeleteMaterialAsync(string accessToken, Guid materialId, CancellationToken ct = default)
    {
        using var request = Authorized(HttpMethod.Delete, $"api/materials/{materialId}", accessToken);
        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }



    public async Task UpdateSubjectAsync(string accessToken, Guid subjectId, string name, string? description, CancellationToken ct = default)
    {
        using var request = Authorized(HttpMethod.Put, $"api/subjects/{subjectId}", accessToken);
        request.Content = JsonContent.Create(new { name, description });
        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task DeleteSubjectAsync(string accessToken, Guid subjectId, CancellationToken ct = default)
    {
        using var request = Authorized(HttpMethod.Delete, $"api/subjects/{subjectId}", accessToken);
        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task DeleteQuestionSetAsync(string accessToken, Guid questionSetId, CancellationToken ct = default)
    {
        using var request = Authorized(HttpMethod.Delete, $"api/question-sets/{questionSetId}", accessToken);
        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task<IReadOnlyList<QuestionSetSummary>> GetQuestionSetsAsync(string accessToken, CancellationToken ct = default)
    {
        using var request = Authorized(HttpMethod.Get, "api/question-sets", accessToken);
        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<QuestionSetSummary>>(JsonOptions, ct) ?? [];
    }

    public async Task<TestStartResponse?> StartTestAsync(string accessToken, Guid questionSetId, CancellationToken ct = default)
    {
        using var request = Authorized(HttpMethod.Post, $"api/tests/{questionSetId}/start", accessToken);
        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TestStartResponse>(JsonOptions, ct);
    }

    public async Task<TestSubmissionResponse?> SubmitTestAsync(string accessToken, Guid attemptId, IReadOnlyList<TestAnswerInput> answers, CancellationToken ct = default)
    {
        using var request = Authorized(HttpMethod.Post, $"api/tests/{attemptId}/submit", accessToken);
        request.Content = JsonContent.Create(new { answers });
        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TestSubmissionResponse>(JsonOptions, ct);
    }

    public async Task<TestResultsResponse?> GetTestResultsAsync(string accessToken, Guid attemptId, CancellationToken ct = default)
    {
        using var request = Authorized(HttpMethod.Get, $"api/tests/{attemptId}/results", accessToken);
        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TestResultsResponse>(JsonOptions, ct);
    }


    public async Task<AdminOverviewSummary?> GetAdminOverviewAsync(string accessToken, CancellationToken ct = default)
    {
        using var request = Authorized(HttpMethod.Get, "api/admin/overview", accessToken);
        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<AdminOverviewSummary>(JsonOptions, ct);
    }

    public async Task<DashboardSummary?> GetDashboardAsync(string accessToken, CancellationToken ct = default)
    {
        using var request = Authorized(HttpMethod.Get, "api/dashboard", accessToken);
        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<DashboardSummary>(JsonOptions, ct);
    }

    public async Task<FlashcardListResponse?> GetFlashcardsAsync(string accessToken, bool dueOnly = true, CancellationToken ct = default)
    {
        using var request = Authorized(HttpMethod.Get, $"api/flashcards?dueOnly={dueOnly.ToString().ToLowerInvariant()}&take=50", accessToken);
        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<FlashcardListResponse>(JsonOptions, ct);
    }



    public async Task CreateQuestionSetAsync(string accessToken, string title, IReadOnlyList<ManualQuestionInput> questions, CancellationToken ct = default)
    {
        using var request = Authorized(HttpMethod.Post, "api/question-sets", accessToken);
        request.Content = JsonContent.Create(new
        {
            title,
            studyMaterialId = (Guid?)null,
            questions
        });
        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task GenerateQuestionsAsync(string accessToken, Guid materialId, int count = 5, CancellationToken ct = default)
    {
        using var request = Authorized(HttpMethod.Post, "api/ai/questions/generate", accessToken);
        request.Content = JsonContent.Create(new { studyMaterialId = materialId, count, title = (string?)null });
        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task ReviewFlashcardAsync(string accessToken, Guid questionId, string rating, CancellationToken ct = default)
    {
        using var request = Authorized(HttpMethod.Post, $"api/flashcards/{questionId}/review", accessToken);
        request.Content = JsonContent.Create(new { rating });
        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }

    private async Task<ApiAuthResponse?> SendAuthAsync(string path, object body, CancellationToken ct)
    {
        using var response = await httpClient.PostAsJsonAsync(path, body, ct);
        var payload = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
        {
            var message = "The request could not be completed.";
            try
            {
                using var json = JsonDocument.Parse(payload);
                message = json.RootElement.TryGetProperty("message", out var value)
                    ? value.GetString() ?? message
                    : json.RootElement.TryGetProperty("title", out value)
                        ? value.GetString() ?? message
                        : message;
            }
            catch (JsonException) { }
            throw new ApiRequestException(message);
        }
        return JsonSerializer.Deserialize<ApiAuthResponse>(payload, JsonOptions);
    }

    private static HttpRequestMessage Authorized(HttpMethod method, string path, string token)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }
}

public sealed record ApiHealthResponse(string Status, string Service);
public sealed record ApiAuthResponse(string UserId, string Email, string DisplayName, IReadOnlyList<string> Roles,
    string AccessToken, DateTime AccessTokenExpiresAtUtc, string RefreshToken, DateTime RefreshTokenExpiresAtUtc);
public sealed record SubjectSummary(Guid Id, string Name, string? Description, DateTime CreatedUtc);
public sealed record StudyMaterialSummary(Guid Id, Guid SubjectId, string Title, string Content, DateTime CreatedUtc);

public sealed record ManualQuestionInput(int Type, string Prompt, string CorrectAnswer, string? Explanation, string Difficulty, int Order, IReadOnlyList<ManualQuestionOptionInput> Options);
public sealed record ManualQuestionOptionInput(string Text, bool IsCorrect);
public sealed record QuestionSetSummary(Guid Id, string Title, string Source, int QuestionCount, DateTime CreatedUtc);
public sealed record TestStartResponse(Guid Id, DateTime StartedUtc, IReadOnlyList<TestQuestionSummary> Questions);
public sealed record TestQuestionSummary(Guid Id, int Type, string Prompt, IReadOnlyList<TestOptionSummary> Options);
public sealed record TestOptionSummary(Guid Id, string Text);
public sealed record TestAnswerInput(Guid QuestionId, string Answer);
public sealed record TestSubmissionResponse(Guid Id, int TotalQuestions, int CorrectAnswers, decimal ScorePercent, IReadOnlyList<TestAnswerResult> Review);
public sealed record TestResultsResponse(Guid Id, DateTime StartedUtc, DateTime? SubmittedUtc, int TotalQuestions, int CorrectAnswers, decimal ScorePercent, IReadOnlyList<TestAnswerResult> Answers);
public sealed record TestAnswerResult(Guid QuestionId, string Answer, bool IsCorrect, string? Prompt = null, string? CorrectAnswer = null);
public sealed record AdminOverviewSummary(int TotalUsers, int TotalSubjects, int TotalStudyMaterials, int TotalQuestionSets, int TotalQuestions, int CompletedTests);
public sealed record DashboardSummary(int SubjectCount, int StudyMaterialCount, int QuestionSetCount, int QuestionCount, int CompletedTests, decimal AverageScore, int DueFlashcards, IReadOnlyList<RecentTestSummary> RecentTests);
public sealed record RecentTestSummary(Guid Id, Guid QuestionSetId, DateTime StartedUtc, DateTime? SubmittedUtc, int TotalQuestions, int CorrectAnswers, decimal ScorePercent);
public sealed record FlashcardListResponse(int TotalDue, IReadOnlyList<FlashcardSummary> Cards);
public sealed record FlashcardSummary(Guid Id, Guid QuestionSetId, string SetTitle, int Type, string Prompt, string CorrectAnswer, string Explanation, string Difficulty, IReadOnlyList<TestOptionSummary> Options, DateTime DueUtc, int? Repetitions, int? IntervalDays);

public sealed class ApiRequestException(string message) : Exception(message);
