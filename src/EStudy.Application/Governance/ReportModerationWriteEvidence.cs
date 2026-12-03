using System.Security.Cryptography;
using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Domain.Governance;

namespace EStudy.Application.Governance;

// Prepared evidence only. No storage, no success response. The future use case
// must check current authorization/scope and resolve the retry receipt before
// calculating a transition, then commit report + audit + receipt atomically.
public sealed class ReportModerationRequest
{
    private ReportModerationRequest(Guid key, string fingerprint)
    {
        Key = key;
        Fingerprint = fingerprint;
    }

    public Guid Key { get; }
    public string Fingerprint { get; }

    public static ReportModerationRequest Create(Guid actorId, Guid reportId, Guid key, ModerationDecision decision)
    {
        if (actorId == Guid.Empty || reportId == Guid.Empty || key == Guid.Empty)
            throw new UseCaseException(400, "reports.invalid_request_key", "Request identifiers are required.");

        // Fixed, versioned field order and canonical normalized decision text.
        // The hash is internal retry evidence; do not expose it in logs/API.
        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("contract", "uc29-decision-v1");
            writer.WriteString("actorId", actorId);
            writer.WriteString("reportId", reportId);
            writer.WriteString("action", decision.Action.ToString());
            writer.WriteString("revision", decision.ExpectedRevision);
            writer.WriteString("reason", decision.Reason);
            writer.WriteString("outcome", decision.Outcome);
            if (decision.AssigneeId is Guid assignee)
                writer.WriteString("assigneeId", assignee);
            else
                writer.WriteNull("assigneeId");
            writer.WriteEndObject();
        }
        return new ReportModerationRequest(key, Convert.ToHexString(SHA256.HashData(buffer.ToArray())));
    }

    public void RequireSamePayload(string storedFingerprint)
    {
        if (!string.Equals(Fingerprint, storedFingerprint, StringComparison.Ordinal))
            throw new UseCaseException(409, "reports.retry_conflict", "This request key was used for a different decision.");
    }
}

// No reason/outcome free text, reporter identity, or credentials in audit details.
// Outcome here is the resulting stage, not the moderator's narrative.
public sealed class ReportModerationAuditFact
{
    private ReportModerationAuditFact(Guid actorId, Guid reportId, ModerationAction action,
        ModerationStage previousStage, ModerationStage nextStage, Guid previousRevision,
        Guid nextRevision, Guid? assignedAdminId, DateTimeOffset occurredAt, Guid correlationId)
    {
        ActorId = actorId;
        ReportId = reportId;
        Action = action;
        PreviousStage = previousStage;
        NextStage = nextStage;
        PreviousRevision = previousRevision;
        NextRevision = nextRevision;
        AssignedAdminId = assignedAdminId;
        OccurredAt = occurredAt;
        CorrelationId = correlationId;
    }

    public Guid ActorId { get; }
    public Guid ReportId { get; }
    public ModerationAction Action { get; }
    public ModerationStage PreviousStage { get; }
    public ModerationStage NextStage { get; }
    public Guid PreviousRevision { get; }
    public Guid NextRevision { get; }
    public Guid? AssignedAdminId { get; }
    public DateTimeOffset OccurredAt { get; }
    public Guid CorrelationId { get; }

    public static ReportModerationAuditFact Prepare(Guid actorId, Guid reportId, ModerationDecision decision,
        ModerationStage previousStage, Guid previousRevision, Guid nextRevision, DateTimeOffset occurredAt, Guid correlationId)
    {
        if (actorId == Guid.Empty || reportId == Guid.Empty || correlationId == Guid.Empty ||
            nextRevision == Guid.Empty || nextRevision == previousRevision)
            throw new UseCaseException(400, "reports.invalid_audit_fact", "Audit identifiers and a new revision are required.");
        var nextStage = decision.NextStage(previousStage, previousRevision);
        return new ReportModerationAuditFact(actorId, reportId, decision.Action, previousStage,
            nextStage, previousRevision, nextRevision, decision.AssigneeId, occurredAt.ToUniversalTime(), correlationId);
    }
}
