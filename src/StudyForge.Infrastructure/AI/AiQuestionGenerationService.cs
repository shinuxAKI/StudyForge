using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using StudyForge.Application.AI;
using StudyForge.Domain.Questions;

namespace StudyForge.Infrastructure.AI;

public sealed class AiQuestionGenerationService(
    HttpClient http,
    IOptions<AiGenerationOptions> options,
    IConfiguration configuration) : IQuestionGenerationService
{
    private readonly AiGenerationOptions _options = options.Value;
    private readonly string? _apiKey = configuration["Assistant:GeminiApiKey"];

    private const string DefaultModel = "gemini-3.5-flash-lite";

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<GeneratedQuestion>> GenerateAsync(
        string material,
        int count,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
            throw new InvalidOperationException(
                "Gemini API key is missing. Configure Assistant:GeminiApiKey.");

        if (string.IsNullOrWhiteSpace(material))
            throw new ArgumentException(
                "Study material cannot be empty.", nameof(material));

        var model = string.IsNullOrWhiteSpace(_options.Model)
            ? DefaultModel
            : _options.Model;

        var prompt = $$"""
            You are StudyForge's question-generation engine.

            Create exactly {{count}} distinct study questions using ONLY
            the supplied source material.

            Return one valid JSON object with this structure:
            {
              "questions": [
                {
                  "type": "MultipleChoice",
                  "prompt": "Question text",
                  "correctAnswer": "Correct answer",
                  "explanation": "Explanation supported by the material",
                  "difficulty": "Easy",
                  "options": [
                    { "text": "Option A", "isCorrect": true }
                  ]
                }
              ]
            }

            Rules:
            - Allowed types: MultipleChoice, TrueFalse, FillInBlank, ShortAnswer.
            - Use these exact type names.
            - Allowed difficulty values: Easy, Medium, Hard.
            - MultipleChoice must have exactly 4 options and exactly 1 correct option.
            - TrueFalse must have exactly 2 options and exactly 1 correct option.
            - CorrectAnswer must exactly match the correct option for choice questions.
            - FillInBlank and ShortAnswer must have an empty options array: [].
            - Always include the options property.
            - Questions must be distinct and understandable.
            - Do not invent facts outside the supplied material.
            - Explanations must be supported by the source.
            - Return JSON only. Do not include Markdown fences.

            SOURCE MATERIAL:
            {{material}}
            """;

        var body = new
        {
            contents = new[]
            {
                new
                {
                    role = "user",
                    parts = new[] { new { text = prompt } }
                }
            },
            generationConfig = new
            {
                responseMimeType = "application/json",
                temperature = 0.3
            }
        };

        var endpoint =
            $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent";

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Add("x-goog-api-key", _apiKey);
        request.Content = JsonContent.Create(body);

        using var response = await http.SendAsync(request, cancellationToken);
        var responseText =
            await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Gemini question generation failed ({(int)response.StatusCode}): {responseText}");
        }

        using var document = JsonDocument.Parse(responseText);

        var content = document.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString();

        if (string.IsNullOrWhiteSpace(content))
            throw new JsonException("Gemini returned empty content.");

        var envelope = JsonSerializer.Deserialize<Envelope>(content, JsonOptions)
            ?? throw new JsonException("Gemini returned empty JSON.");

        return ValidateAndConvert(envelope.Questions, count);
    }

    private static IReadOnlyList<GeneratedQuestion> ValidateAndConvert(
        List<QuestionDto>? questions,
        int count)
    {
        if (questions is null || questions.Count != count)
            throw new JsonException(
                $"AI returned an unexpected question count. Expected {count}, received {questions?.Count ?? 0}.");

        var prompts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<GeneratedQuestion>();

        foreach (var q in questions)
        {
            if (!Enum.TryParse<QuestionType>(
                    q.Type?.Trim(), true, out var type) ||
                !Enum.IsDefined(type))
            {
                throw new JsonException(
                    $"AI returned an unsupported question type: '{q.Type}'.");
            }

            var prompt = q.Prompt?.Trim();
            var answer = q.CorrectAnswer?.Trim();
            var explanation = q.Explanation?.Trim();
            var difficulty = q.Difficulty?.Trim();

            if (string.IsNullOrWhiteSpace(prompt) ||
                prompt.Length > 1000)
                throw new JsonException(
                    "AI returned an empty or excessively long question prompt.");

            if (string.IsNullOrWhiteSpace(answer))
                throw new JsonException(
                    $"Question '{prompt}' has no correct answer.");

            if (string.IsNullOrWhiteSpace(explanation))
                throw new JsonException(
                    $"Question '{prompt}' has no explanation.");

            if (!prompts.Add(prompt))
                throw new JsonException(
                    $"AI returned a duplicate question: '{prompt}'.");

            var normalizedDifficulty = difficulty?.ToLowerInvariant() switch
            {
                "easy" => "Easy",
                "medium" => "Medium",
                "hard" => "Hard",
                _ => throw new JsonException(
                    $"Question '{prompt}' has an invalid difficulty: '{difficulty}'.")
            };

            var options = q.Options ?? [];

            if (type is QuestionType.MultipleChoice or QuestionType.TrueFalse)
            {
                var expected = type == QuestionType.TrueFalse ? 2 : 4;

                if (options.Count != expected)
                    throw new JsonException(
                        $"Question '{prompt}' requires exactly {expected} options, but received {options.Count}.");

                if (options.Any(o => string.IsNullOrWhiteSpace(o.Text)))
                    throw new JsonException(
                        $"Question '{prompt}' contains an empty option.");

                if (options.Count(o => o.IsCorrect) != 1)
                    throw new JsonException(
                        $"Question '{prompt}' must have exactly one correct option.");

                if (!options.Any(o =>
                    o.IsCorrect &&
                    string.Equals(
                        o.Text.Trim(),
                        answer,
                        StringComparison.OrdinalIgnoreCase)))
                {
                    throw new JsonException(
                        $"Correct answer does not match the correct option for question '{prompt}'.");
                }
            }
            else if (options.Count != 0)
            {
                throw new JsonException(
                    $"Non-choice question '{prompt}' unexpectedly contains options.");
            }

            result.Add(new GeneratedQuestion(
                type,
                prompt,
                answer,
                explanation,
                normalizedDifficulty,
                options.Select(o => new GeneratedOption(
                    o.Text.Trim(), o.IsCorrect)).ToList()));
        }

        return result;
    }

    private sealed record Envelope(List<QuestionDto>? Questions);

    private sealed record QuestionDto(
        string? Type,
        string? Prompt,
        string? CorrectAnswer,
        string? Explanation,
        string? Difficulty,
        List<OptionDto>? Options);

    private sealed record OptionDto(string? Text, bool IsCorrect);
}
