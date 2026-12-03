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

    private static readonly TimeSpan IdleLimit = TimeSpan.FromSeconds(120);

    // P-06 / BR-027: the deadline is inclusive and independent of request
    // arrival frequency. Reads and background heartbeats never refresh it.
    public bool AutoPauseIfIdle(DateTimeOffset now, Guid revision)
    {
        if (Status != SessionStatus.Active || now - LastActivityAt < IdleLimit)
            return false;
        PauseAt(LastActivityAt + IdleLimit, now, revision);
        return true;
    }

    public bool Pause(DateTimeOffset now, Guid revision)
    {
        RequireOpen();
        if (Status == SessionStatus.Paused) return false;
        if (AutoPauseIfIdle(now, revision)) return true;
        PauseAt(now < LastActivityAt ? LastActivityAt : now, now, revision);
        return true;
    }

    public bool Resume(DateTimeOffset now, Guid revision)
    {
        RequireOpen();
        // An explicit resume may discover an expired Active session.
        AutoPauseIfIdle(now, revision);
        if (Status == SessionStatus.Active) return false;
        var resumedAt = now < PausedAt!.Value ? PausedAt.Value : now;
        SetRevision(revision, resumedAt);
        Status = SessionStatus.Active;
        LastActivityAt = resumedAt;
        PausedAt = null;
        return true;
    }

    // Call only after a learning action is accepted, using the same
    // server timestamp as the idle guard. A read/poll/replayed key must
    // never call this method.
    public void RecordAcceptedActivity(DateTimeOffset now, Guid revision)
    {
        if (Status != SessionStatus.Active || now - LastActivityAt >= IdleLimit)
            throw new DomainException("learning.session_paused", "Resume the session before recording learning activity.");
        SetRevision(revision, now);
        if (now > LastActivityAt) LastActivityAt = now;
    }

    private void PauseAt(DateTimeOffset pausedAt, DateTimeOffset observedAt, Guid revision)
    {
        SetRevision(revision, observedAt < pausedAt ? pausedAt : observedAt);
        Status = SessionStatus.Paused;
        PausedAt = pausedAt;
    }

    private void RequireOpen()
    {
        if (!IsOpen)
            throw new DomainException("learning.session_not_open", "Only an open session can change state.");
    }

    private void SetRevision(Guid revision, DateTimeOffset now)
    {
        if (revision == Guid.Empty)
            throw new DomainException("learning.invalid_id", "Revision is required.");
        Revision = revision;
        UpdatedAt = now < UpdatedAt ? UpdatedAt : now;
    }

    // BR-025: starting over ends the open session; its history is kept.
    public void Abandon(DateTimeOffset now, Guid revision)
    {
        RequireOpen();
        SetRevision(revision, now);
        Status = SessionStatus.Abandoned;
        EndedAt = UpdatedAt;
        PausedAt = null;
    }

    private static string RequireText(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > max)
            throw new DomainException("learning.invalid_text", "Text is required and must fit the length limit.");
        return value.Trim();
    }
}
