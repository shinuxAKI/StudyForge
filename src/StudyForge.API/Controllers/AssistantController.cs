using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyForge.Infrastructure.AI;

namespace StudyForge.API.Controllers;

[ApiController]
[Authorize(Policy = "StudentOrAdmin")]
[Route("api/assistant")]
public sealed class AssistantController(
    AssistantResearchService assistant) : ControllerBase
{
    [HttpPost("chat")]
    public async Task<IActionResult> Chat(
        AssistantChatRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
            return BadRequest(new { message = "Please enter a question." });

        if (request.Message.Length > 2000)
            return BadRequest(new { message = "Your question must be 2,000 characters or fewer." });

        try
        {
            var result = await assistant.AskAsync(
                request.Message.Trim(),
                cancellationToken);

            return Ok(new
            {
                answer = result.Answer,
                sources = result.Sources.Select(source => new
                {
                    title = source.Title,
                    url = source.Url
                })
            });
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (
            ex is HttpRequestException or
            InvalidOperationException or
            System.Text.Json.JsonException or
            TaskCanceledException)
        {
            return Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Assistant temporarily unavailable",
                detail: "The Assistant could not complete your research request. Please try again shortly.");
        }
    }
}

public sealed record AssistantChatRequest(string Message);
