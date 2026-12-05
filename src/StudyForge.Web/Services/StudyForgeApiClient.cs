using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace StudyForge.Web.Services;

public sealed class StudyForgeApiClient(
    HttpClient httpClient,
    IHttpClientFactory httpClientFactory)
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    // HEALTH
    public Task<ApiHealthResponse?> GetHealthAsync(CancellationToken ct = default) =>
        httpClient.GetFromJsonAsync<ApiHealthResponse>("api/health", ct);

    // AUTHENTICATION
    public Task<ApiAuthResponse?> LoginAsync(
        string email, string password, CancellationToken ct = default) =>
        SendAuthAsync("api/auth/login", new { email, password }, ct);

    public Task<ApiAuthResponse?> RegisterAsync(
        string displayName, string email, string password,
        CancellationToken ct = default) =>
        SendAuthAsync("api/auth/register",
            new { displayName, email, password }, ct);

    public Task<ApiAuthResponse?> RefreshAsync(
        string refreshToken, CancellationToken ct = default) =>
        SendAuthAsync("api/auth/refresh", new { refreshToken }, ct);

    public async Task LogoutAsync(
        string refreshToken, CancellationToken ct = default)
    {
        using var response = await httpClient.PostAsJsonAsync(
            "api/auth/logout", new { refreshToken }, ct);

        await EnsureSuccessAsync(response, ct);
    }

    // SUBJECTS
    public async Task<IReadOnlyList<SubjectSummary>> GetSubjectsAsync(
        string accessToken, CancellationToken ct = default)
    {
        using var response = await SendAuthorizedAsync(
            HttpMethod.Get, "api/subjects", accessToken, ct);

        return await ReadAsync<List<SubjectSummary>>(response, ct) ?? [];
    }

    public async Task CreateSubjectAsync(
        string accessToken, string name, string? description,
        CancellationToken ct = default)
    {
        await SendAuthorizedAsync(
            HttpMethod.Post, "api/subjects", accessToken, ct,
            new { name, description });
    }

    public async Task UpdateSubjectAsync(
        string accessToken, Guid id, string name, string? description,
        CancellationToken ct = default)
    {
        await SendAuthorizedAsync(
            HttpMethod.Put, $"api/subjects/{id}", accessToken, ct,
            new { name, description });
    }

    public async Task DeleteSubjectAsync(
        string accessToken, Guid id, CancellationToken ct = default)
    {
        await SendAuthorizedAsync(
            HttpMethod.Delete, $"api/subjects/{id}", accessToken, ct);
    }

    // STUDY MATERIALS
    public async Task<IReadOnlyList<StudyMaterialSummary>> GetMaterialsAsync(
        string accessToken, Guid subjectId, CancellationToken ct = default)
    {
        using var response = await SendAuthorizedAsync(
            HttpMethod.Get, $"api/subjects/{subjectId}/materials",
            accessToken, ct);

        return await ReadAsync<List<StudyMaterialSummary>>(response, ct) ?? [];
    }

    public async Task CreateMaterialAsync(
        string accessToken, Guid subjectId, string title, string content,
        CancellationToken ct = default)
    {
        await SendAuthorizedAsync(
            HttpMethod.Post, $"api/subjects/{subjectId}/materials",
            accessToken, ct, new { title, content });
    }

    public async Task UpdateMaterialAsync(
        string accessToken, Guid id, string title, string content,
        CancellationToken ct = default)
    {
        await SendAuthorizedAsync(
            HttpMethod.Put, $"api/materials/{id}", accessToken, ct,
            new { title, content });
    }

    public async Task DeleteMaterialAsync(
        string accessToken, Guid id, CancellationToken ct = default)
    {
        await SendAuthorizedAsync(
            HttpMethod.Delete, $"api/materials/{id}", accessToken, ct);
    }

    // QUESTION SETS
    public async Task<IReadOnlyList<QuestionSetSummary>> GetQuestionSetsAsync(
        string accessToken, CancellationToken ct = default)
    {
        using var response = await SendAuthorizedAsync(
            HttpMethod.Get, "api/question-sets", accessToken, ct);

        return await ReadAsync<List<QuestionSetSummary>>(response, ct) ?? [];
    }

    public async Task DeleteQuestionSetAsync(
        string accessToken, Guid id, CancellationToken ct = default)
    {
        await SendAuthorizedAsync(
            HttpMethod.Delete, $"api/question-sets/{id}", accessToken, ct);
    }

    public async Task CreateQuestionSetAsync(
        string accessToken,
        string title,
        IReadOnlyList<ManualQuestionInput> questions,
        CancellationToken ct = default)
    {
        var payload = new
        {
            title,
            studyMaterialId = (Guid?)null,
            questions = questions.Select(q => new
            {
                q.Type,
                q.Prompt,
                q.CorrectAnswer,
                q.Explanation,
                q.Difficulty,
                q.Order,
                options = q.Options.Select(o => new
                {
                    o.Text,
                    o.IsCorrect
                }).ToList()
            }).ToList()
        };

        await SendAuthorizedAsync(
            HttpMethod.Post, "api/question-sets", accessToken, ct, payload);
    }

    // AI QUESTION GENERATION
    public async Task GenerateQuestionsAsync(
        string accessToken, Guid materialId, int count,
        CancellationToken ct = default)
    {
        await SendAuthorizedAsync(
            HttpMethod.Post, "api/ai/questions/generate", accessToken, ct,
            new
            {
                studyMaterialId = materialId,
                count,
                title = (string?)null
            });
    }

    // DASHBOARD
    public async Task<DashboardSummary?> GetDashboardAsync(
        string accessToken, CancellationToken ct = default)
    {
        using var response = await SendAuthorizedAsync(
            HttpMethod.Get, "api/dashboard", accessToken, ct);

        return await ReadAsync<DashboardSummary>(response, ct);
    }

    // ADMINISTRATION
    public async Task<AdminOverviewSummary?> GetAdminOverviewAsync(
        string accessToken, CancellationToken ct = default)
    {
        using var response = await SendAuthorizedAsync(
            HttpMethod.Get, "api/admin/overview", accessToken, ct);

        return await ReadAsync<AdminOverviewSummary>(response, ct);
    }

    // TESTS
    public async Task<TestStartResponse?> StartTestAsync(
        string accessToken, Guid questionSetId,
        CancellationToken ct = default)
    {
        using var response = await SendAuthorizedAsync(
            HttpMethod.Post, $"api/tests/{questionSetId}/start",
            accessToken, ct);

        return await ReadAsync<TestStartResponse>(response, ct);
    }

    public async Task SubmitTestAsync(
        string accessToken, Guid attemptId,
        IReadOnlyList<TestAnswerInput> answers,
        CancellationToken ct = default)
    {
        using var response = await SendAuthorizedAsync(
            HttpMethod.Post, $"api/tests/{attemptId}/submit",
            accessToken, ct, new { answers });

        await EnsureSuccessAsync(response, ct);
    }

    public async Task<TestResultsResponse?> GetTestResultsAsync(
        string accessToken, Guid attemptId,
        CancellationToken ct = default)
    {
        using var response = await SendAuthorizedAsync(
            HttpMethod.Get, $"api/tests/{attemptId}/results",
            accessToken, ct);

        return await ReadAsync<TestResultsResponse>(response, ct);
    }

    // FLASHCARDS
    public async Task<FlashcardListResponse?> GetFlashcardsAsync(
        string accessToken, bool dueOnly = true,
        CancellationToken ct = default)
    {
        var path = $"api/flashcards?dueOnly={dueOnly.ToString().ToLowerInvariant()}&take=30";

        using var response = await SendAuthorizedAsync(
            HttpMethod.Get, path, accessToken, ct);

        return await ReadAsync<FlashcardListResponse>(response, ct);
    }

    public async Task ReviewFlashcardAsync(
        string accessToken, Guid questionId, string rating,
        CancellationToken ct = default)
    {
        await SendAuthorizedAsync(
            HttpMethod.Post, $"api/flashcards/{questionId}/review",
            accessToken, ct, new { rating });
    }

    // AI ASSISTANT
public async Task<AssistantChatResponse?> ChatWithAssistantAsync(
    string accessToken, string message,
    CancellationToken ct = default)
{
    var assistantClient =
        httpClientFactory.CreateClient("StudyForgeAssistant");

    using var request = new HttpRequestMessage(
        HttpMethod.Post, "api/assistant/chat");

    request.Headers.Authorization =
        new System.Net.Http.Headers.AuthenticationHeaderValue(
            "Bearer", accessToken);

    request.Content = System.Net.Http.Json.JsonContent.Create(
        new { message }, options: JsonOptions);

    using var response = await assistantClient.SendAsync(request, ct);

    await EnsureSuccessAsync(response, ct);

    return await ReadAsync<AssistantChatResponse>(response, ct);
}

    // SHARED HTTP HELPERS
    private async Task<ApiAuthResponse?> SendAuthAsync(
        string path, object body, CancellationToken ct)
    {
        using var response = await httpClient.PostAsJsonAsync(path, body, ct);

        await EnsureSuccessAsync(response, ct);

        return await ReadAsync<ApiAuthResponse>(response, ct);
    }

    private async Task<HttpResponseMessage> SendAuthorizedAsync(
        HttpMethod method,
        string path,
        string accessToken,
        CancellationToken ct,
        object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        if (body is not null)
            request.Content = JsonContent.Create(body, options: JsonOptions);

        var response = await httpClient.SendAsync(request, ct);

        try
        {
            await EnsureSuccessAsync(response, ct);
            return response;
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    private static async Task<T?> ReadAsync<T>(
        HttpResponseMessage response, CancellationToken ct)
    {
        if (response.Content.Headers.ContentLength == 0)
            return default;

        return await response.Content.ReadFromJsonAsync<T>(JsonOptions, ct);
    }

    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
            return;

        var payload = await response.Content.ReadAsStringAsync(ct);
        var message = $"StudyForge API returned {(int)response.StatusCode} ({response.StatusCode}).";

        try
        {
            using var json = JsonDocument.Parse(payload);

            if (json.RootElement.TryGetProperty("message", out var value) &&
                value.ValueKind == JsonValueKind.String)
            {
                message = value.GetString() ?? message;
            }
            else if (json.RootElement.TryGetProperty("title", out value) &&
                     value.ValueKind == JsonValueKind.String)
            {
                message = value.GetString() ?? message;
            }
            else if (json.RootElement.TryGetProperty("detail", out value) &&
                     value.ValueKind == JsonValueKind.String)
            {
                message = value.GetString() ?? message;
            }
        }
        catch (JsonException)
        {
            if (!string.IsNullOrWhiteSpace(payload))
                message += " " + payload;
        }

        throw new ApiRequestException(message);
    }
}

// RESPONSE MODELS

public sealed record ApiHealthResponse(
    string Status,
    string Service);

public sealed record ApiAuthResponse(
    string UserId,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles,
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc);

public sealed record SubjectSummary(
    Guid Id,
    string Name,
    string? Description,
    DateTime CreatedUtc);

public sealed record MaterialSummary(
    Guid Id,
    string Title,
    string Content,
    DateTime CreatedUtc,
    DateTime? UpdatedUtc);

public sealed record StudyMaterialSummary(
    Guid Id,
    string Title,
    string Content,
    DateTime CreatedUtc,
    DateTime? UpdatedUtc);

public sealed record QuestionSetSummary(
    Guid Id,
    string Title,
    string Source,
    int QuestionCount,
    DateTime CreatedUtc);

public sealed record AdminOverviewSummary(
    int TotalUsers,
    int TotalSubjects,
    int TotalStudyMaterials,
    int TotalQuestionSets,
    int TotalQuestions,
    int CompletedTests);

public sealed record DashboardSummary(
    int SubjectCount,
    int StudyMaterialCount,
    int QuestionSetCount,
    int QuestionCount,
    int CompletedTests,
    decimal AverageScore,
    int DueFlashcards,
    IReadOnlyList<RecentTestSummary> RecentTests);

public sealed record RecentTestSummary(
    Guid Id,
    Guid QuestionSetId,
    DateTime StartedUtc,
    DateTime? SubmittedUtc,
    int TotalQuestions,
    int CorrectAnswers,
    decimal ScorePercent);

public sealed record TestAnswerInput(
    Guid QuestionId,
    string Answer);

public sealed record TestStartResponse(
    Guid Id,
    DateTime StartedUtc,
    IReadOnlyList<TestQuestionSummary> Questions);

public sealed record TestQuestionSummary(
    Guid Id,
    int Type,
    string Prompt,
    IReadOnlyList<TestOptionSummary> Options);

public sealed record TestOptionSummary(
    Guid Id,
    string Text);

public sealed record TestResultsResponse(
    Guid Id,
    DateTime StartedUtc,
    DateTime? SubmittedUtc,
    int TotalQuestions,
    int CorrectAnswers,
    decimal ScorePercent,
    IReadOnlyList<TestResultAnswerSummary> Answers);

public sealed record TestResultAnswerSummary(
    Guid QuestionId,
    string? Prompt,
    string? Answer,
    string? CorrectAnswer,
    bool IsCorrect);

public sealed record FlashcardListResponse(
    int TotalDue,
    IReadOnlyList<FlashcardSummary> Cards);

public sealed record FlashcardSummary(
    Guid Id,
    Guid QuestionSetId,
    string SetTitle,
    int Type,
    string Prompt,
    string CorrectAnswer,
    string? Explanation,
    string Difficulty,
    IReadOnlyList<FlashcardOptionSummary> Options,
    DateTime? DueUtc,
    int? Repetitions,
    int? IntervalDays);

public sealed record FlashcardOptionSummary(
    Guid Id,
    string Text);

public sealed record AssistantChatResponse(
    string Answer,
    IReadOnlyList<AssistantSourceSummary> Sources);

public sealed record AssistantSourceSummary(
    string Title,
    string Url);

public sealed record ManualQuestionInput(
    int Type,
    string Prompt,
    string CorrectAnswer,
    string? Explanation,
    string Difficulty,
    int Order,
    IReadOnlyList<ManualQuestionOptionInput> Options);

public sealed record ManualQuestionOptionInput(
    string Text,
    bool IsCorrect);

public sealed class ApiRequestException(string message)
    : Exception(message);
