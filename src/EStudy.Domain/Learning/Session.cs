using EStudy.Domain.Common;
using EStudy.Domain.Content;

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
    private readonly List<SessionActivity> _activities = [];
    private Session() { }
    // Null for pre-UC-20 sessions; their saved text remains authoritative.
    public int? SnapshotVersion { get; private set; }
    public int? IdleTimeoutSeconds { get; private set; }
    public string? AttemptSelection { get; private set; }
    public IReadOnlyList<SessionActivity> Activities => _activities.OrderBy(a => a.Position).ToList().AsReadOnly();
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
        decimal threshold, Guid revision, DateTimeOffset now, ThresholdSource thresholdSource = ThresholdSource.Global)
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
        if (threshold is < 0 or > 100 || !Enum.IsDefined(thresholdSource))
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
            ThresholdSource = thresholdSource,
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

    // UC-06: snapshot the enrolled version, not a current publication or
    // mutable authoring DTO. Only approved settings are pinned (P-01/02/03/06).
    public static Session CreateFromLesson(Guid id, Guid enrollmentId, CourseVersion version, Lesson lesson,
        SessionMode mode, string requestKey, string payloadHash, decimal threshold, ThresholdSource thresholdSource,
        Guid revision, DateTimeOffset now)
    {
        if (!version.Lessons.Contains(lesson))
            throw new DomainException("learning.invalid_snapshot", "Lesson does not belong to the version.");
        var blocks = lesson.Blocks.OrderBy(b => b.Position).ToArray();
        if (blocks.Length == 0 || blocks.Any(b => b.LessonId != lesson.Id)
            || blocks.Select(b => b.Id).Distinct().Count() != blocks.Length
            || blocks.Where((b, index) => b.Position != index + 1).Any()
            || blocks.Where(b => b.Exercise is not null).Select(b => b.Exercise!.Id).Distinct().Count()
                != blocks.Count(b => b.Exercise is not null))
            throw new DomainException("learning.invalid_snapshot", "Lesson activity order is invalid.");
        var session = Create(id, enrollmentId, version.Id, lesson.Id, mode, lesson.Title,
            lesson.InstructionText, requestKey, payloadHash, threshold, revision, now, thresholdSource);
        session._activities.AddRange(blocks.Select(b => SessionActivity.Capture(id, b)));
        session.SnapshotVersion = 1;
        session.IdleTimeoutSeconds = 120;
        session.AttemptSelection = "LatestValidFinal";
        return session;
    }

    // BR-025: starting over ends the open session; its history is kept.
    public void Abandon(DateTimeOffset now, Guid revision)
    {
        if (!IsOpen)
            throw new DomainException("learning.session_not_open", "Only an open session can be abandoned.");
        if (revision == Guid.Empty || revision == Revision)
            throw new DomainException("learning.invalid_id", "A new revision is required.");
        Revision = revision;
        UpdatedAt = now < UpdatedAt ? UpdatedAt : now;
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
