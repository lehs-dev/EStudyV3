using System.Globalization;
using EStudy.Domain.Common;
using EStudy.Domain.Retention;

namespace EStudy.Domain.Engagement;

// Candidate from trusted, final learning facts only. Persistence must enforce
// unique (UserId, SourceKey) in the same transaction as the source fact.
public sealed record XpGrant
{
    private XpGrant(string sourceKey, int delta)
    {
        SourceKey = sourceKey;
        Delta = delta;
    }

    public string SourceKey { get; }
    public int Delta { get; }

    public static XpGrant LessonCompleted(Guid logicalLessonId)
        => new($"lesson-complete:{RequireId(logicalLessonId):D}", 20);

    // Caller must supply an approved perfect-result eligibility fact, not
    // the rounded display score, a client claim or a snapshot lesson ID.
    public static XpGrant? LessonPerfect(Guid logicalLessonId, bool eligiblePerfect)
    {
        RequireId(logicalLessonId);
        return eligiblePerfect ? new($"lesson-perfect:{logicalLessonId:D}", 10) : null;
    }

    public static XpGrant? Review(Guid reviewLogId, DateTimeOffset previousDueAt,
        DateTimeOffset reviewedAt, RecallRating rating)
    {
        RequireId(reviewLogId);
        if (!Enum.IsDefined(rating))
            throw new DomainException("engagement.invalid_rating", "Invalid recall rating.");
        return reviewedAt >= previousDueAt && rating != RecallRating.Again
            ? new($"srs-due:{reviewLogId:D}", 2)
            : null;
    }

    public static XpGrant? DailyGoal(StudyDayWindow day, long activeSeconds)
    {
        if (activeSeconds < 0 || activeSeconds > (day.EndUtc - day.StartUtc).TotalSeconds)
            throw new DomainException("engagement.invalid_duration", "Invalid active duration.");
        return activeSeconds >= day.GoalMinutes * 60L
            ? new($"daily-goal:{day.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}", 15)
            : null;
    }

    // No check-in, early review or section-grant factory: section requires
    // an approved stable logical identity before any award can be enabled.
    private static Guid RequireId(Guid id)
        => id != Guid.Empty ? id
            : throw new DomainException("engagement.invalid_identity", "Stable source identity is required.");
}
