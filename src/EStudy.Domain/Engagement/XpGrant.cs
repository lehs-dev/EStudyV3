using EStudy.Domain.Common;
using EStudy.Domain.Retention;

namespace EStudy.Domain.Engagement;

public enum XpGrantKind { LessonCompleted, LessonPerfect, DueReview, DailyGoal, SectionCompleted, Reversal }

// BR-038 and P-04. Only a finalized server fact is eligible for a grant.
public sealed record XpGrant
{
    private XpGrant(XpGrantKind kind, string sourceKey, int delta)
    {
        Kind = kind;
        SourceKey = sourceKey;
        Delta = delta;
    }

    public XpGrantKind Kind { get; }
    public string SourceKey { get; }
    public int Delta { get; }

    public static XpGrant LessonCompleted(Guid logicalLessonId) =>
        new(XpGrantKind.LessonCompleted, $"lesson-complete:{RequireId(logicalLessonId):D}", 20);

    public static XpGrant? LessonPerfect(Guid logicalLessonId, bool eligiblePerfect)
    {
        RequireId(logicalLessonId);
        return eligiblePerfect ? new(XpGrantKind.LessonPerfect, $"lesson-perfect:{logicalLessonId:D}", 10) : null;
    }

    public static XpGrant? Review(Guid reviewLogId, DateTimeOffset previousDueAt, DateTimeOffset reviewedAt, RecallRating rating)
    {
        RequireId(reviewLogId);
        if (!Enum.IsDefined(rating))
            throw new DomainException("engagement.invalid_rating", "Invalid recall rating.");
        return reviewedAt >= previousDueAt && rating != RecallRating.Again
            ? new(XpGrantKind.DueReview, $"srs-due:{reviewLogId:D}", 2) : null;
    }

    public static XpGrant SectionCompleted(Guid logicalSectionId) =>
        new(XpGrantKind.SectionCompleted, $"section-complete:{RequireId(logicalSectionId):D}", 50);

    public static XpGrant DailyGoal(Guid studyDayId) =>
        new(XpGrantKind.DailyGoal, $"daily-goal:{RequireId(studyDayId):D}", 15);

    private static Guid RequireId(Guid id) => id != Guid.Empty ? id :
        throw new DomainException("engagement.invalid_identity", "Stable source identity is required.");
}
