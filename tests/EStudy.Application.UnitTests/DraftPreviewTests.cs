using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Content;

namespace EStudy.Application.UnitTests;

public sealed class DraftPreviewTests
{
    private sealed class Reader(CourseVersion course) : IDraftPreviewReader
    {
        public int Reads { get; private set; }
        public Task<CourseVersion?> FindAsync(Guid id, CancellationToken ct)
        {
            Reads++;
            return Task.FromResult<CourseVersion?>(course.Id == id ? course : null);
        }
    }

    private sealed class SpyEvaluator : IPreviewActivityEvaluator
    {
        public int Calls { get; private set; }
        public PreviewEvaluation Evaluate(ContentBlock block, JsonElement answer)
        {
            Calls++;
            Assert.NotNull(block.Exercise);
            Assert.Contains("/1", block.Exercise!.EvaluatorVersion);
            Assert.Equal(JsonValueKind.Object, answer.ValueKind);
            return new(true, block.Exercise.MaxPoints, block.Exercise.MaxPoints, block.Exercise.Feedback);
        }
    }

    private static (CourseVersion Course, Actor Owner, Guid LessonId) Fixture()
    {
        var owner = new Actor(Guid.NewGuid(), new HashSet<string> { Permissions.Create });
        var course = CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), owner.Id, "Preview", ProficiencyLevel.A1, Guid.NewGuid());
        var lesson = Guid.NewGuid();
        course.AddLesson(lesson, "Lesson", "Instruction", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        course.AddExercise(lesson, ExerciseType.Mcq,
            """{"prompt":"Choose","options":[{"id":"a","text":"A","rubric":"NESTED_SECRET"},{"id":"b","text":"B"}],"answer":"PROMPT_SECRET"}""",
            """{"correctOptionIds":["b"]}""", "FEEDBACK_SECRET", 3, true, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        course.AddExercise(lesson, ExerciseType.FillBlank, """{"prompt":"___ and ___"}""",
            """{"acceptedAnswers":[["FILL_SECRET"],["other"]]}""", "FEEDBACK_SECRET", 2, true, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        course.AddExercise(lesson, ExerciseType.Typing, """{"prompt":"Type"}""",
            """{"expected":"TYPING_SECRET"}""", "FEEDBACK_SECRET", 1, true, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        return (course, owner, lesson);
    }

    [Fact]
    public async Task SafeProjectionAndSubmitDelegationForEveryTypeWithoutMutation()
    {
        var (course, owner, lesson) = Fixture();
        var revision = course.Revision;
        var evaluator = new SpyEvaluator();
        var service = new DraftPreviewUseCases(new Reader(course), [evaluator]);
        var preview = await service.GetAsync(owner, course.Id, lesson, revision, default);
        Assert.Equal(new[] { "instruction", "mcq", "fill-blank", "typing" }, preview.Activities.Select(a => a.Type));
        Assert.Equal(2, preview.Activities[2].BlankCount);
        Assert.Equal(2, preview.Activities[1].Options!.Count);
        var json = JsonSerializer.Serialize(preview);
        foreach (var secret in new[] { "SECRET", "correctOptionIds", "acceptedAnswers", "expected", "rubric", "feedback" })
            Assert.DoesNotContain(secret, json, StringComparison.OrdinalIgnoreCase);
        using var input = JsonDocument.Parse("{}");
        foreach (var activity in preview.Activities.Skip(1))
        {
            var result = await service.SubmitAsync(owner, course.Id, lesson, revision, activity.ExerciseId!.Value, input.RootElement, default);
            Assert.True(result.Simulated);
            Assert.Equal("FEEDBACK_SECRET", result.Feedback);
        }
        Assert.Equal(3, evaluator.Calls);
        Assert.Equal(revision, course.Revision);
        Assert.Equal(PublicationStatus.Draft, course.Status);
    }

    [Fact]
    public async Task PermissionOwnerRevisionAndLockAreCheckedOnBothOperations()
    {
        var (course, owner, lesson) = Fixture();
        var reader = new Reader(course);
        var spy = new SpyEvaluator();
        var service = new DraftPreviewUseCases(reader, [spy]);
        var foreign = new Actor(Guid.NewGuid(), owner.Permissions);
        var denied = new Actor(owner.Id, new HashSet<string>());
        var exercise = course.Lessons.Single().Blocks[1].Exercise!.Id;
        using var input = JsonDocument.Parse("{}");

        async Task AssertDenied(Actor actor, Guid revision, int status, string code)
        {
            var get = await Assert.ThrowsAsync<UseCaseException>(() => service.GetAsync(actor, course.Id, lesson, revision, default));
            var submit = await Assert.ThrowsAsync<UseCaseException>(() => service.SubmitAsync(actor, course.Id, lesson, revision, exercise, input.RootElement, default));
            Assert.Equal(status, get.Status); Assert.Equal(code, get.Code);
            Assert.Equal(status, submit.Status); Assert.Equal(code, submit.Code);
        }
        await AssertDenied(denied, course.Revision, 403, "access.denied");
        Assert.Equal(0, reader.Reads);
        await AssertDenied(foreign, course.Revision, 404, "content.not_found");
        await AssertDenied(owner, Guid.NewGuid(), 409, "content.stale_revision");
        course.SubmitForReview(Guid.NewGuid());
        await AssertDenied(owner, course.Revision, 409, "content.not_editable");
        Assert.Equal(0, spy.Calls);
    }

    [Fact]
    public async Task MissingSharedEvaluatorFailsClosed()
    {
        var (course, owner, lesson) = Fixture();
        var service = new DraftPreviewUseCases(new Reader(course), []);
        using var input = JsonDocument.Parse("{}");
        var exercise = course.Lessons.Single().Blocks[1].Exercise!.Id;
        var error = await Assert.ThrowsAsync<UseCaseException>(() => service.SubmitAsync(owner, course.Id, lesson, course.Revision, exercise, input.RootElement, default));
        Assert.Equal(503, error.Status);
        Assert.Equal("content.preview_evaluator_unavailable", error.Code);
    }
}
