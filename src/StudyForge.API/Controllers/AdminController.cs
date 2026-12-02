using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyForge.Infrastructure.Persistence;

namespace StudyForge.API.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminController(StudyForgeDbContext db) : ControllerBase
{
    [HttpGet("access")]
    public IActionResult CheckAccess()
    {
        return Ok(new
        {
            message = "Administrator access granted.",
            user = User.Identity?.Name
        });
    }

    [HttpGet("overview")]
    public async Task<IActionResult> Overview(CancellationToken ct)
    {
        var users = await db.Users.CountAsync(ct);
        var subjects = await db.Subjects.CountAsync(ct);
        var materials = await db.StudyMaterials.CountAsync(ct);
        var questionSets = await db.QuestionSets.CountAsync(ct);
        var questions = await db.Questions.CountAsync(ct);
        var completedTests = await db.TestAttempts.CountAsync(attempt => attempt.Status == StudyForge.Domain.Assessment.TestAttemptStatus.Submitted, ct);

        return Ok(new
        {
            TotalUsers = users,
            TotalSubjects = subjects,
            TotalStudyMaterials = materials,
            TotalQuestionSets = questionSets,
            TotalQuestions = questions,
            CompletedTests = completedTests
        });
    }
}
