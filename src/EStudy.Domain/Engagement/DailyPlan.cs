using EStudy.Domain.Common;

namespace EStudy.Domain.Engagement;

[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<PlanTaskKind>))]
public enum PlanTaskKind { Resume, Assignment, DueReview, CurriculumLesson, EnrollmentLesson, NewVocabulary }

public sealed record PlanCandidate(PlanTaskKind Kind, string Scope, string Title, int? Seconds, Guid TargetId,
    Guid? CourseVersionId = null, Guid? LessonId = null, Guid? EnrollmentId = null, Guid? CycleRevision = null,
    Guid? CurriculumVersionId = null, Guid? ChapterId = null, Guid? CurriculumItemId = null);
public sealed record PlanTask(Guid Id, PlanCandidate Target, DateTimeOffset AddedAt, string Status, Guid? CompletionFactId = null,
    string? Reason = null);
public sealed record PlanSkip(string Scope, string Reason);
public sealed record PlanSelection(IReadOnlyList<PlanTask> Tasks, IReadOnlyList<PlanSkip> Skipped);

public static class PlanDurationV1
{
    public const string Version = "duration/1";
    public static int? Activity(string schema, int? authoredSeconds = null)
    {
        int? fallback = schema switch
        {
            "instruction/1" => 60, "mcq/1" => 30, "fill-blank/1" => 45, "typing/1" => 60,
            _ => null
        };
        return fallback is null ? null : authoredSeconds is > 0 ? authoredSeconds : fallback;
    }
    public static int? Lesson(IEnumerable<int?> activities)
    {
        long total = 0;
        foreach (var seconds in activities)
        {
            if (seconds is not > 0) return null;
            total += seconds.Value;
            if (total > int.MaxValue) return null;
        }
        return total > 0 ? (int)total : null;
    }
    public const int DueReviewSeconds = 30;
    public const int NewVocabularySeconds = 60;
}

public static class DailyPlanner
{
    public const string Version = "planner/1";
    // Sources arrive in policy order, with stable tie-breaks applied by the projection.
    // Historical unavailable tasks never consume budget; completed/in-progress tasks do.
    public static PlanSelection Select(int budgetSeconds, IEnumerable<PlanCandidate> candidates,
        IEnumerable<PlanTask> previous, DateTimeOffset now)
    {
        if (budgetSeconds <= 0) throw new DomainException("plan.invalid_budget", "Positive budget required.");
        var old = previous.ToArray();
        var output = old.Where(t => t.Status is "Completed" or "InProgress").ToList();
        var used = output.Where(t => t.Status != "Unavailable").Sum(t => (long)t.Target.Seconds!.Value);
        var seen = output.Where(t => t.Status != "Unavailable").Select(t => t.Target.Scope).ToHashSet(StringComparer.Ordinal);
        var prior = old.Where(t => t.Status is "Pending" or "Unavailable").ToDictionary(t => t.Target.Scope, StringComparer.Ordinal);
        var skipped = new List<PlanSkip>();
        foreach (var candidate in candidates)
        {
            if (!seen.Add(candidate.Scope)) continue;
            if (candidate.Seconds is not > 0)
            {
                skipped.Add(new(candidate.Scope, "missing_estimate"));
                continue;
            }
            var existing = prior.GetValueOrDefault(candidate.Scope);
            var same = existing is not null && existing.Target.Kind == candidate.Kind && existing.Target.TargetId == candidate.TargetId
                && existing.Target.CurriculumItemId == candidate.CurriculumItemId;
            var seconds = same ? existing!.Target.Seconds!.Value : candidate.Seconds.Value;
            if (seconds > budgetSeconds - used)
            {
                skipped.Add(new(candidate.Scope, "budget"));
                continue;
            }
            output.Add(existing is null ? new(Guid.NewGuid(), candidate, now, "Pending") :
                existing with { Target = candidate with { Seconds = seconds }, Status = "Pending",
                    AddedAt = existing.Status == "Unavailable" || !same ? now : existing.AddedAt, Reason = null });
            used += seconds;
        }
        foreach (var task in prior.Values.Where(t => output.All(x => x.Id != t.Id)))
            output.Add(task with { Status = "Unavailable", Reason = task.Reason ?? "not_selected" });
        return new(output, skipped);
    }
}
