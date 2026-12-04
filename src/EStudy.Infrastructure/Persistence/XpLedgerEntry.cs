using EStudy.Domain.Engagement;

namespace EStudy.Infrastructure.Persistence;

internal sealed class XpLedgerEntry
{
    private XpLedgerEntry() { }

    public XpLedgerEntry(Guid learnerId, XpGrant grant, Guid sourceId, DateTimeOffset at)
    {
        Id = Guid.NewGuid();
        LearnerId = learnerId;
        SourceKey = grant.SourceKey;
        Kind = grant.Kind;
        Delta = grant.Delta;
        OccurredAt = at.ToUniversalTime();
        switch (grant.Kind)
        {
            case XpGrantKind.DueReview: ReviewLogId = sourceId; break;
            case XpGrantKind.DailyGoal: StudyDayId = sourceId; break;
            case XpGrantKind.LessonCompleted or XpGrantKind.LessonPerfect: SessionId = sourceId; break;
            default: throw new ArgumentOutOfRangeException(nameof(grant));
        }
    }

    public Guid Id { get; private set; }
    public Guid LearnerId { get; private set; }
    public string SourceKey { get; private set; } = null!;
    public XpGrantKind Kind { get; private set; }
    public int Delta { get; private set; }
    public Guid? SessionId { get; private set; }
    public Guid? ReviewLogId { get; private set; }
    public Guid? StudyDayId { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
}
