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
        if (grant.Kind == XpGrantKind.DueReview) ReviewLogId = sourceId;
        else SessionId = sourceId;
    }

    public Guid Id { get; private set; }
    public Guid LearnerId { get; private set; }
    public string SourceKey { get; private set; } = null!;
    public XpGrantKind Kind { get; private set; }
    public int Delta { get; private set; }
    public Guid? SessionId { get; private set; }
    public Guid? ReviewLogId { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
}
