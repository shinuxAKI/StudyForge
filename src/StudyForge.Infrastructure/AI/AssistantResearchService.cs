
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace StudyForge.Infrastructure.AI;

public sealed class AssistantResearchService(
    HttpClient httpClient,
    IConfiguration configuration,
    ILogger<AssistantResearchService> logger)
{
    private const string TavilyEndpoint = "https://api.tavily.com/search";
    private const string GeminiEndpoint =
        "https://generativelanguage.googleapis.com/v1beta/interactions";

    private const string DefaultModel = "gemini-3.8-flash";

    public async Task<AssistantReply> AskAsync(
        string question,
        CancellationToken cancellationToken = default)
    {
        var tavilyKey = configuration["Assistant:TavilyApiKey"];
        var geminiKey = configuration["Assistant:GeminiApiKey"];
        var model = configuration["Assistant:GeminiModel"];

        if (string.IsNullOrWhiteSpace(tavilyKey))
            throw new InvalidOperationException("The Tavily API key is not configured.");

        if (string.IsNullOrWhiteSpace(geminiKey))
            throw new InvalidOperationException("The Gemini API key is not configured.");

        model = string.IsNullOrWhiteSpace(model) ? DefaultModel : model;

        var timer = Stopwatch.StartNew();

        logger.LogInformation("Assistant: Starting Tavily research.");

        IReadOnlyList<AssistantSource> sources;

        try
        {
            sources = await SearchAsync(tavilyKey, question, cancellationToken);

            logger.LogInformation(
                "Assistant: Tavily completed in {ElapsedMs} ms. Sources: {Count}",
                timer.ElapsedMilliseconds, sources.Count);
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "Assistant: Tavily failed after {ElapsedMs} ms.",
                timer.ElapsedMilliseconds);
            throw;
        }

        if (sources.Count == 0)
            throw new InvalidOperationException(
                "The research search did not return any usable sources. Please try a different question.");

        timer.Restart();

        logger.LogInformation("Assistant: Starting Gemini answer generation.");

        string answer;

        try
        {
            answer = await GenerateAnswerAsync(
                geminiKey, model, question, sources, cancellationToken);

            logger.LogInformation(
                "Assistant: Gemini completed in {ElapsedMs} ms.",
                timer.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "Assistant: Gemini failed after {ElapsedMs} ms.",
                timer.ElapsedMilliseconds);
            throw;
        }

        return new AssistantReply(answer, sources);
    }

    private async Task<IReadOnlyList<AssistantSource>> SearchAsync(
        string apiKey,
        string question,
        CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsJsonAsync(
            TavilyEndpoint,
            new
            {
                api_key = apiKey,
                query = question,
                search_depth = "basic",
                max_results = 5,
                include_answer = false,
                include_raw_content = false
            },
            cancellationToken);

        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(cancellationToken));

        if (!document.RootElement.TryGetProperty("results", out var results) ||
            results.ValueKind != JsonValueKind.Array)
            return [];

        var sources = new List<AssistantSource>();

        foreach (var item in results.EnumerateArray())
        {
            var title = GetString(item, "title");
            var url = GetString(item, "url");
            var content = GetString(item, "content");

            if (string.IsNullOrWhiteSpace(title) ||
                string.IsNullOrWhiteSpace(url) ||
                string.IsNullOrWhiteSpace(content))
                continue;

            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp &&
                 uri.Scheme != Uri.UriSchemeHttps))
                continue;

            sources.Add(new AssistantSource(
                title.Trim(),
                uri.ToString(),
                content.Trim()));
        }

        return sources;
    }

    private async Task<string> GenerateAnswerAsync(
        string apiKey,
        string model,
        string question,
        IReadOnlyList<AssistantSource> sources,
        CancellationToken cancellationToken)
    {
        var research = new StringBuilder();

        for (var i = 0; i < sources.Count; i++)
        {
            var source = sources[i];

            research.AppendLine($"SOURCE [{i + 1}]");
            research.AppendLine($"Title: {source.Title}");
            research.AppendLine($"URL: {source.Url}");
            research.AppendLine($"Information: {source.Content}");
            research.AppendLine();
        }

        var instructions = """
            You are StudyForge Assistant, a helpful study and research assistant.

            Answer the student's question clearly and accurately.
            Use the supplied research sources when they are relevant.
            Cite factual claims from those sources using [1], [2], etc.
            Only use citation numbers that correspond to the supplied sources.
            Never invent sources, URLs, quotations, statistics, or citations.
            If the sources do not establish something, say so.
            Explain difficult study concepts in beginner-friendly language.
            Use headings and bullet points when they improve readability.
            You may use your general knowledge for educational explanations,
            but distinguish it from claims supported by the supplied research.
            Do not claim that you browsed a source beyond the information supplied.
            """;

        var input = $"""
            STUDENT QUESTION:
            {question}

            RESEARCH RESULTS:
            {research}

            Write a useful answer to the student's question.
            """;

        using var request = new HttpRequestMessage(
            HttpMethod.Post, GeminiEndpoint);

        request.Headers.Add("x-goog-api-key", apiKey);

        request.Content = JsonContent.Create(new
        {
            model,
            store = false,
            system_instruction = instructions,
            input
        });

        using var response = await httpClient.SendAsync(
            request, cancellationToken);

        var responseText = await response.Content.ReadAsStringAsync(
            cancellationToken);

        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException(
                $"Gemini returned HTTP {(int)response.StatusCode}: {responseText}");

        using var document = JsonDocument.Parse(responseText);

        var answer = ExtractAnswer(document.RootElement);

        if (string.IsNullOrWhiteSpace(answer))
            throw new InvalidOperationException(
                "Gemini returned an empty answer. Please try again.");

        return answer.Trim();
    }

    private static string ExtractAnswer(JsonElement root)
    {
        var parts = new List<string>();

        if (root.TryGetProperty("steps", out var steps) &&
            steps.ValueKind == JsonValueKind.Array)
        {
            foreach (var step in steps.EnumerateArray())
            {
                if (GetString(step, "type") != "model_output")
                    continue;

                if (!step.TryGetProperty("content", out var content))
                    continue;

                if (content.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in content.EnumerateArray())
                    {
                        var text = GetString(item, "text");

                        if (!string.IsNullOrWhiteSpace(text))
                            parts.Add(text);
                    }
                }
                else if (content.ValueKind == JsonValueKind.String)
                {
                    parts.Add(content.GetString() ?? "");
                }
            }
        }

        return string.Join("\n\n", parts);
    }

    private static string GetString(JsonElement element, string property)
    {
        return element.ValueKind == JsonValueKind.Object &&
               element.TryGetProperty(property, out var value) &&
               value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? ""
            : "";
    }
}

public sealed record AssistantSource(string Title, string Url, string Content);

public sealed record AssistantReply(
    string Answer,
    IReadOnlyList<AssistantSource> Sources);
