using StudyForge.Domain.Assessment;
using StudyForge.Domain.Questions;
using StudyForge.Domain.StudyContent;
using Xunit;

namespace StudyForge.Tests;

public sealed class ArchitectureSmokeTests
{
    [Fact]
    public void QuestionModel_ExposesAllSupportedQuestionTypes()
    {
        Assert.Equal(
            new[] { QuestionType.MultipleChoice, QuestionType.TrueFalse, QuestionType.FillInBlank, QuestionType.ShortAnswer },
            Enum.GetValues<QuestionType>());
    }

    [Fact]
    public void NewQuestionSet_DefaultsToManualSourceAndEmptyQuestionCollection()
    {
        var set = new QuestionSet();

        Assert.Equal("Manual", set.Source);
        Assert.Empty(set.Questions);
        Assert.NotEqual(Guid.Empty, set.Id);
    }

    [Fact]
    public void NewTestAttempt_StartsInProgress()
    {
        var attempt = new TestAttempt();

        Assert.Equal(TestAttemptStatus.InProgress, attempt.Status);
        Assert.Null(attempt.SubmittedUtc);
        Assert.Empty(attempt.Answers);
    }

    [Fact]
    public void NewSubject_HasGeneratedIdentityAndEmptyMaterials()
    {
        var subject = new Subject();

        Assert.NotEqual(Guid.Empty, subject.Id);
        Assert.Empty(subject.Materials);
    }
}
