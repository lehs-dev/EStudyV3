using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Governance;
using EStudy.Domain.Common;
using EStudy.Domain.Governance;

namespace EStudy.Application.UnitTests;

public sealed class ReportModerationWriteEvidenceTests
{
    private readonly Guid _actor = Guid.NewGuid();
    private readonly Guid _report = Guid.NewGuid();
    private readonly Guid _key = Guid.NewGuid();
    private readonly Guid _revision = Guid.NewGuid();

    [Fact]
    public void EquivalentNormalizedRetryHasSameFingerprint()
    {
        var first = Request(Decision("  reason  ", " outcome "));
        var retry = Request(Decision("reason", "outcome"));
        Assert.Equal(first.Key, retry.Key);
        Assert.Equal(first.Fingerprint, retry.Fingerprint);
        Assert.Equal(64, retry.Fingerprint.Length);
        retry.RequireSamePayload(first.Fingerprint);
    }

    [Fact]
    public void ChangedReasonOutcomeRevisionActionOrTargetConflicts()
    {
        var first = Request(Decision("reason", "outcome"));
        var changed = new[]
        {
            Request(Decision("other", "outcome")),
            Request(Decision("reason", "other")),
            Request(ModerationDecision.Create(ModerationAction.Resolve, Guid.NewGuid(), "reason", "outcome", null)),
            Request(ModerationDecision.Create(ModerationAction.Dismiss, _revision, "reason", "outcome", null)),
            ReportModerationRequest.Create(_actor, Guid.NewGuid(), _key, Decision("reason", "outcome"))
        };
        foreach (var retry in changed)
            Assert.Equal(409, Assert.Throws<UseCaseException>(() => retry.RequireSamePayload(first.Fingerprint)).Status);
    }

    [Fact]
    public void AssignmentFingerprintIncludesAssigneeAndActor()
    {
        var first = Request(ModerationDecision.Create(ModerationAction.Assign, _revision, "reason", null, Guid.NewGuid()));
        var changed = Request(ModerationDecision.Create(ModerationAction.Assign, _revision, "reason", null, Guid.NewGuid()));
        Assert.NotEqual(first.Fingerprint, changed.Fingerprint);
        Assert.NotEqual(Request(Decision("reason", "outcome")).Fingerprint,
            ReportModerationRequest.Create(Guid.NewGuid(), _report, _key, Decision("reason", "outcome")).Fingerprint);
        Assert.Equal(400, Assert.Throws<UseCaseException>(() =>
            ReportModerationRequest.Create(_actor, _report, Guid.Empty, Decision("reason", "outcome"))).Status);
    }

    [Fact]
    public void AuditFactCapturesTransitionWithoutNarrativeOrReporterPii()
    {
        var revision = Guid.NewGuid();
        var correlation = Guid.NewGuid();
        var timestamp = new DateTimeOffset(2026, 12, 3, 14, 0, 0, TimeSpan.FromHours(7));
        var fact = ReportModerationAuditFact.Prepare(_actor, _report, Decision("private-reason", "private-outcome"),
            ModerationStage.Assigned, _revision, revision, timestamp, correlation);
        Assert.Equal(_actor, fact.ActorId);
        Assert.Equal(_report, fact.ReportId);
        Assert.Equal(ModerationStage.Assigned, fact.PreviousStage);
        Assert.Equal(ModerationStage.Resolved, fact.NextStage);
        Assert.Equal(_revision, fact.PreviousRevision);
        Assert.Equal(revision, fact.NextRevision);
        Assert.Equal(correlation, fact.CorrelationId);
        Assert.Equal(TimeSpan.Zero, fact.OccurredAt.Offset);
        Assert.Equal(timestamp, fact.OccurredAt);
        var json = JsonSerializer.Serialize(fact);
        Assert.DoesNotContain("private-reason", json);
        Assert.DoesNotContain("private-outcome", json);
        Assert.False(json.Contains("reporter", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void AuditPreparationRejectsStaleTerminalAndUnchangedRevision()
    {
        var decision = Decision("reason", "outcome");
        Assert.Equal("reports.concurrent_update", Assert.Throws<DomainException>(() =>
            ReportModerationAuditFact.Prepare(_actor, _report, decision, ModerationStage.Assigned,
                Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UnixEpoch, Guid.NewGuid())).Code);
        Assert.Equal("reports.terminal_state", Assert.Throws<DomainException>(() =>
            ReportModerationAuditFact.Prepare(_actor, _report, decision, ModerationStage.Resolved,
                _revision, Guid.NewGuid(), DateTimeOffset.UnixEpoch, Guid.NewGuid())).Code);
        Assert.Equal("reports.invalid_audit_fact", Assert.Throws<UseCaseException>(() =>
            ReportModerationAuditFact.Prepare(_actor, _report, decision, ModerationStage.Assigned,
                _revision, _revision, DateTimeOffset.UnixEpoch, Guid.NewGuid())).Code);
    }

    private ModerationDecision Decision(string reason, string outcome) =>
        ModerationDecision.Create(ModerationAction.Resolve, _revision, reason, outcome, null);

    private ReportModerationRequest Request(ModerationDecision decision) =>
        ReportModerationRequest.Create(_actor, _report, _key, decision);
}
