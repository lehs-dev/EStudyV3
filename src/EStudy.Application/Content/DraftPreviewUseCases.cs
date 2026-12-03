using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;

namespace EStudy.Application.Content;

// Read-only port: no unit of work, enrollment or session dependencies.
public interface IDraftPreviewReader
{
    Task<CourseVersion?> FindAsync(Guid id, CancellationToken ct);
}

// Integration seam for UC-07. The adapter must use the pinned evaluator,
// never client-provided rubric or feedback, and must be side-effect free.
// Until UC-07 supplies the adapter, requests fail closed (503).
public interface IPreviewActivityEvaluator
{
    PreviewEvaluation Evaluate(ContentBlock block, JsonElement answer);
}

public sealed record PreviewEvaluation(bool Correct, int EarnedPoints, int MaxPoints, string? Feedback);
public sealed record ActivityOptionDto(string Id, string Text);
public sealed record ActivityViewDto(Guid Id, int Position, string Type, string SchemaVersion,
    Guid? ExerciseId = null, string? EvaluatorVersion = null, string? Text = null,
    IReadOnlyList<ActivityOptionDto>? Options = null, int? BlankCount = null,
    int? MaxPoints = null, bool? Required = null, string? Error = null);
public sealed record DraftLessonPreviewDto(Guid CourseVersionId, Guid LessonId, Guid Revision,
    string Title, IReadOnlyList<ActivityViewDto> Activities);
public sealed record DraftPreviewResultDto(Guid ExerciseId, bool Correct, int EarnedPoints,
    int MaxPoints, string? Feedback, bool Simulated = true);

// Candidate shared public activity projection; UC-07 can reuse/replace this
// encoder after agreeing the contract. Never serialize raw prompt JSON:
// UC-20 permits extra properties, including nested option properties.
public static class ActivityViewEncoder
{
    public static ActivityViewDto Encode(ContentBlock block)
    {
        ActivityViewDto Unsupported() => new(block.Id, block.Position, "unsupported",
            block.SchemaVersion, Error: "Block không hợp lệ hoặc chưa được hỗ trợ.");

        try
        {
            using var document = JsonDocument.Parse(block.Payload);
            var payload = document.RootElement;
            if (block.Type == BlockType.Instruction && block.SchemaVersion == "instruction/1"
                && block.Exercise is null && payload.ValueKind == JsonValueKind.Object
                && payload.TryGetProperty("text", out var instruction)
                && instruction.ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(instruction.GetString()))
                return new(block.Id, block.Position, "instruction", block.SchemaVersion, Text: instruction.GetString());

            if (block.Type != BlockType.Exercise || block.Exercise is not { } exercise
                || exercise.EvaluatorVersion != block.SchemaVersion
                || exercise.MaxPoints is < 1 or > 100)
                return Unsupported();

            var type = block.SchemaVersion switch
            {
                "mcq/1" => ExerciseType.Mcq,
                "fill-blank/1" => ExerciseType.FillBlank,
                "typing/1" => ExerciseType.Typing,
                _ => (ExerciseType?)null
            };
            if (type is null) return Unsupported();
            ExerciseSchema.Validate(type.Value, block.Payload, exercise.AnswerJson);
            var prompt = payload.GetProperty("prompt").GetString()!;
            IReadOnlyList<ActivityOptionDto>? options = type == ExerciseType.Mcq
                ? payload.GetProperty("options").EnumerateArray().Select(option =>
                    new ActivityOptionDto(option.GetProperty("id").GetString()!, option.GetProperty("text").GetString()!)).ToArray()
                : null;
            int? blankCount = type == ExerciseType.FillBlank
                ? prompt.Split("___", StringSplitOptions.None).Length - 1 : null;
            return new(block.Id, block.Position, block.SchemaVersion.Split('/')[0], block.SchemaVersion,
                exercise.Id, exercise.EvaluatorVersion, prompt, options, blankCount,
                exercise.MaxPoints, exercise.Required);
        }
        // Legacy or malformed rows must not crash the lesson or expose raw
        // JSON/validation details. UC-20's current validator may throw
        // InvalidOperationException for a non-object answer.
        catch (Exception ex) when (ex is JsonException or DomainException or InvalidOperationException or KeyNotFoundException)
        {
            return Unsupported();
        }
    }
}

public sealed class DraftPreviewUseCases(IDraftPreviewReader reader, IEnumerable<IPreviewActivityEvaluator> evaluators)
{
    public async Task<DraftLessonPreviewDto> GetAsync(Actor actor, Guid versionId, Guid lessonId,
        Guid revision, CancellationToken ct)
    {
        var lesson = await LoadAsync(actor, versionId, lessonId, revision, ct);
        return new(versionId, lessonId, revision, lesson.Title,
            lesson.Blocks.OrderBy(b => b.Position).Select(ActivityViewEncoder.Encode).ToArray());
    }

    public async Task<DraftPreviewResultDto> SubmitAsync(Actor actor, Guid versionId, Guid lessonId,
        Guid revision, Guid exerciseId, JsonElement answer, CancellationToken ct)
    {
        var lesson = await LoadAsync(actor, versionId, lessonId, revision, ct);
        var block = lesson.Blocks.SingleOrDefault(b => b.Exercise?.Id == exerciseId)
            ?? throw new UseCaseException(404, "content.not_found", "Exercise not found.");
        if (ActivityViewEncoder.Encode(block).Error is not null)
            throw new UseCaseException(409, "content.unsupported_block", "Block không hợp lệ hoặc chưa được hỗ trợ.");
        if (answer.ValueKind != JsonValueKind.Object)
            throw new UseCaseException(400, "learning.invalid_answer", "Answer must be an object.");

        var evaluator = evaluators.SingleOrDefault()
            ?? throw new UseCaseException(503, "content.preview_evaluator_unavailable", "Chưa tích hợp evaluator dùng chung UC-07.");
        var result = evaluator.Evaluate(block, answer);
        return new(exerciseId, result.Correct, result.EarnedPoints, result.MaxPoints, result.Feedback);
    }

    private async Task<Lesson> LoadAsync(Actor actor, Guid versionId, Guid lessonId, Guid revision,
        CancellationToken ct)
    {
        if (!actor.Has(Permissions.Create))
            throw new UseCaseException(403, "access.denied", "Permission denied.");
        var course = await reader.FindAsync(versionId, ct);
        if (course is null || course.AuthorId != actor.Id)
            throw new UseCaseException(404, "content.not_found", "Course not found.");
        if (course.Revision != revision)
            throw new UseCaseException(409, "content.stale_revision", "Refresh the course and retry.");
        if (course.Status is not (PublicationStatus.Draft or PublicationStatus.ChangesRequested))
            throw new UseCaseException(409, "content.not_editable", "Only draft or returned versions can be previewed.");
        return course.Lessons.SingleOrDefault(l => l.Id == lessonId)
            ?? throw new UseCaseException(404, "content.not_found", "Lesson not found.");
    }
}
