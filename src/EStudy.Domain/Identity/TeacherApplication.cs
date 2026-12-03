using EStudy.Domain.Common;

namespace EStudy.Domain.Identity;

public enum TeacherApplicationStatus
{
    Pending,
    Approved,
    Rejected
}

// A submission snapshot, not an API DTO. Field requiredness and limits are pending owner review.
// Do not log this object or project it into notifications/audit.
public sealed class TeacherApplicationForm(string? fullName, string? bio, string? teachingExperience,
    string? motivation, string? qualificationSummary)
{
    public string? FullName { get; } = fullName;
    public string? Bio { get; } = bio;
    public string? TeachingExperience { get; } = teachingExperience;
    public string? Motivation { get; } = motivation;
    public string? QualificationSummary { get; } = qualificationSummary;
}

public sealed class TeacherApplication
{
    private TeacherApplication(Guid id, Guid applicantLearnerId, Guid? previousApplicationId,
        TeacherApplicationForm form, Guid revision, DateTimeOffset submittedAt)
    {
        if (id == Guid.Empty || applicantLearnerId == Guid.Empty || revision == Guid.Empty)
            throw new DomainException("teacher_application.invalid_identity", "Application, applicant and revision are required.");

        Id = id;
        ApplicantLearnerId = applicantLearnerId;
        PreviousApplicationId = previousApplicationId;
        Form = form ?? throw new DomainException("teacher_application.invalid_form", "Application form is required.");
        Rev = revision;
        SubmittedAt = submittedAt.ToUniversalTime();
    }

    public Guid Id { get; }
    public Guid ApplicantLearnerId { get; }
    public Guid? PreviousApplicationId { get; }
    public TeacherApplicationForm Form { get; }
    public TeacherApplicationStatus Status { get; private set; } = TeacherApplicationStatus.Pending;
    public Guid Rev { get; private set; }
    public DateTimeOffset SubmittedAt { get; }
    public Guid? DecidedBy { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }
    public string? DecisionReason { get; private set; }

    public static TeacherApplication Submit(Guid id, Guid applicantLearnerId, TeacherApplicationForm form,
        Guid revision, DateTimeOffset now) =>
        new(id, applicantLearnerId, null, form, revision, now);

    // Authorization, latest-attempt lookup, one-pending uniqueness and replay are application/SQL concerns.
    public TeacherApplication Reapply(Guid applicantLearnerId, Guid newId, TeacherApplicationForm form,
        Guid revision, DateTimeOffset now)
    {
        if (applicantLearnerId != ApplicantLearnerId)
            throw new DomainException("teacher_application.foreign_applicant", "Only the applicant can resubmit.");
        if (Status != TeacherApplicationStatus.Rejected)
            throw new DomainException("teacher_application.invalid_state", "Only a rejected application can be resubmitted.");
        if (newId == Id || revision == Rev)
            throw new DomainException("teacher_application.invalid_identity", "A resubmission needs a new identity and revision.");
        if (now < DecidedAt!.Value)
            throw new DomainException("teacher_application.invalid_time", "Resubmission cannot precede rejection.");

        return new TeacherApplication(newId, ApplicantLearnerId, Id, form, revision, now);
    }

    // The future authorized use case must persist this decision only in the same transaction
    // as distinct Teacher account/role/link/notification/audit provisioning. No runtime caller yet.
    public void Approve(Guid actorId, Guid expectedRevision, Guid revision, DateTimeOffset now) =>
        Decide(TeacherApplicationStatus.Approved, actorId, expectedRevision, revision, null, now);

    public void Reject(Guid actorId, Guid expectedRevision, Guid revision, string? reason, DateTimeOffset now) =>
        Decide(TeacherApplicationStatus.Rejected, actorId, expectedRevision, revision, reason, now);

    private void Decide(TeacherApplicationStatus status, Guid actorId, Guid expectedRevision,
        Guid revision, string? reason, DateTimeOffset now)
    {
        if (actorId == Guid.Empty)
            throw new DomainException("teacher_application.invalid_identity", "Decision actor is required.");
        if (actorId == ApplicantLearnerId)
            throw new DomainException("teacher_application.self_review", "Applicants cannot decide their own application.");
        if (Status != TeacherApplicationStatus.Pending)
            throw new DomainException("teacher_application.invalid_state", "Only a pending application can be decided.");
        if (expectedRevision != Rev)
            throw new DomainException("teacher_application.stale_revision", "Application revision changed.");
        if (revision == Guid.Empty || revision == Rev)
            throw new DomainException("teacher_application.invalid_revision", "A new revision is required.");
        if (now < SubmittedAt)
            throw new DomainException("teacher_application.invalid_time", "Decision cannot precede submission.");

        Status = status;
        Rev = revision;
        DecidedBy = actorId;
        DecidedAt = now.ToUniversalTime();
        DecisionReason = reason;
    }
}
