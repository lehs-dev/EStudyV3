using EStudy.Domain.Common;

namespace EStudy.Domain.Learning;

// UC-06 (FR-05, BR-019–020, BR-025): one learning session pins a learner
// to an enrollment + lesson version and freezes the lesson content it
// started with, so later version changes never rewrite history. The
// three modes are recorded at start; exercises (UC-20) and answering
// (UC-07) give Practice/Test their distinct behavior later.
public enum SessionMode { Study, Practice, Test }
public enum SessionStatus { Active, Paused, Completed, Abandoned }
public enum ThresholdSource { Global, Course, Lesson }

public sealed class Session
{
    private Session() { }
    public Guid Id { get; private set; }
    public Guid EnrollmentId { get; private set; }
    public Guid CourseVersionId { get; private set; }
    public Guid LessonId { get; private set; }
    public SessionMode Mode { get; private set; }
    public SessionStatus Status { get; private set; }
    public int Cursor { get; private set; }
    public decimal EffectivePassThreshold { get; private set; }
    public ThresholdSource ThresholdSource { get; private set; }
    public string LessonTitle { get; private set; } = null!;
    public string LessonInstruction { get; private set; } = null!;
    public string StartRequestKey { get; private set; } = null!;
    public string StartPayloadHash { get; private set; } = null!;
    public DateTimeOffset StartedAt { get; private set; }
    public DateTimeOffset LastActivityAt { get; private set; }
    public DateTimeOffset? PausedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public DateTimeOffset? EndedAt { get; private set; }
    public Guid Revision { get; private set; }

    public bool IsOpen => Status is SessionStatus.Active or SessionStatus.Paused;

    public static Session Create(
        Guid id, Guid enrollmentId, Guid courseVersionId, Guid lessonId, SessionMode mode,
        string lessonTitle, string lessonInstruction, string requestKey, string payloadHash,
        decimal threshold, Guid revision, DateTimeOffset now)
    {
        if (id == Guid.Empty || enrollmentId == Guid.Empty || courseVersionId == Guid.Empty
            || lessonId == Guid.Empty || revision == Guid.Empty)
            throw new DomainException("learning.invalid_id", "Identifiers are required.");
        if (!Enum.IsDefined(mode))
            throw new DomainException("learning.invalid_mode", "Invalid session mode.");
        if (string.IsNullOrWhiteSpace(requestKey) || requestKey.Trim().Length > 64)
            throw new DomainException("learning.invalid_request_key", "A request key is required.");
        if (string.IsNullOrWhiteSpace(payloadHash) || payloadHash.Length > 64)
            throw new DomainException("learning.invalid_request", "A payload hash is required.");
        if (threshold is < 0 or > 100)
            throw new DomainException("learning.invalid_threshold", "Pass threshold must be 0-100.");
        return new Session
        {
            Id = id,
            EnrollmentId = enrollmentId,
            CourseVersionId = courseVersionId,
            LessonId = lessonId,
            Mode = mode,
            Status = SessionStatus.Active,
            Cursor = 0,
            EffectivePassThreshold = threshold,
            ThresholdSource = ThresholdSource.Global,
            LessonTitle = RequireText(lessonTitle, 160),
            LessonInstruction = RequireText(lessonInstruction, 4000),
            StartRequestKey = requestKey.Trim(),
            StartPayloadHash = payloadHash,
            StartedAt = now,
            LastActivityAt = now,
            UpdatedAt = now,
            Revision = revision
        };
    }

    // BR-025: starting over ends the open session; its history is kept.
    public void Abandon(DateTimeOffset now)
    {
        if (!IsOpen)
            throw new DomainException("learning.session_not_open", "Only an open session can be abandoned.");
        Status = SessionStatus.Abandoned;
        EndedAt = now;
        UpdatedAt = now;
        PausedAt = null;
    }

    private static string RequireText(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > max)
            throw new DomainException("learning.invalid_text", "Text is required and must fit the length limit.");
        return value.Trim();
    }
}
