using System.Security.Cryptography;
using System.Text;
using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

public sealed record SessionDto(
    Guid Id, Guid EnrollmentId, Guid CourseVersionId, Guid LessonId,
    string LessonTitle, string LessonInstruction, string Mode, string Status,
    int Cursor, decimal EffectivePassThreshold, string ThresholdSource,
    DateTimeOffset StartedAt, DateTimeOffset LastActivityAt,
    DateTimeOffset? PausedAt = null, Guid Revision = default);

public interface ISessionRepository
{
    // Open lookup is tracked: starting over abandons the session it finds.
    Task<Session?> FindOpenAsync(Guid enrollmentId, Guid lessonId, CancellationToken ct);
    // Tracked for the shared idle transition on reads and commands.
    Task<Session?> FindByIdAsync(Guid sessionId, CancellationToken ct);
    // The recorded answer for a request key, if that key was already used
    // for a completed start or resume. Kept apart from Sessions because a
    // resume answers with a session another key created.
    Task<SessionStartRequest?> FindRequestAsync(Guid enrollmentId, string requestKey, CancellationToken ct);
    void Add(Session session);
    void AddRequest(SessionStartRequest request);
}

public interface ISessionQueries
{
    Task<SessionDto?> GetAsync(Guid sessionId, Guid userId, CancellationToken ct);
}

public sealed class SessionUseCases(
    ISessionRepository repository,
    ISessionQueries queries,
    IEnrollmentRepository enrollments,
    ICourseRepository courses,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    LearnerOnboarding onboarding)
{
    // FR-05 default pass threshold, source Global: no per-course or
    // per-lesson override exists yet (CourseVersion has no threshold field).
    private const decimal DefaultPassThreshold = 80m;

    // UC-06 (FR-05, BR-019–020, BR-025; P-02): start a lesson session
    // pinned to the enrollment + lesson version. A retry with the same
    // request key returns the same session; the same key with a different
    // payload is a 409. The key is recorded for a resume too, so a key
    // spent on a resume cannot later start a different lesson. An open
    // session for the same enrollment + lesson is resumed when the mode
    // matches; a different mode is a 409 unless the learner explicitly
    // starts over.
    public async Task<SessionDto> StartAsync(
        Actor actor, Guid enrollmentId, Guid lessonId, string mode, string requestKey, bool forceNew,
        CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        if (!TryParseMode(mode, out var sessionMode))
            throw new UseCaseException(400, "learning.invalid_mode", "Mode must be Study, Practice or Test.");
        if (string.IsNullOrWhiteSpace(requestKey) || requestKey.Trim().Length > 64)
            throw new UseCaseException(400, "learning.invalid_request_key", "A request key is required.");
        var enrollment = enrollmentId == Guid.Empty
            ? null
            : await enrollments.FindByIdAsync(enrollmentId, ct);
        if (enrollment is null || enrollment.UserId != actor.Id)
            throw new UseCaseException(404, "content.not_found", "Enrollment not found.");
        var version = await courses.FindAsync(enrollment.CourseVersionId, ct);
        var lesson = version?.Lessons.SingleOrDefault(l => l.Id == lessonId);
        if (lesson is null)
            throw new UseCaseException(404, "content.not_found", "Lesson not found.");
        var key = requestKey.Trim();
        var payloadHash = ComputeHash(lessonId, sessionMode, forceNew);
        var recorded = await repository.FindRequestAsync(enrollmentId, key, ct);
        if (recorded is not null)
        {
            if (recorded.PayloadHash != payloadHash)
                throw new UseCaseException(409, "learning.conflicting_request", "The same request key was used with a different lesson, mode or restart choice.");
            var answered = await repository.FindByIdAsync(recorded.SessionId, ct);
            if (answered is not null) return await ObserveAsync(answered, ct);
        }
        var now = clock.GetUtcNow();
        var open = await repository.FindOpenAsync(enrollmentId, lessonId, ct);
        if (open is not null && !forceNew)
        {
            if (open.Mode != sessionMode)
                throw new UseCaseException(409, "learning.session_mode_conflict", "An open session for this lesson uses a different mode. Resume it or start over.",
                    new Dictionary<string, object?> { ["existingMode"] = open.Mode.ToString() });
            open.AutoPauseIfIdle(now, Guid.NewGuid());
            repository.AddRequest(SessionStartRequest.Create(Guid.NewGuid(), enrollmentId, key, open.Id, payloadHash, now));
            var resolved = await CommitResolvingKeyConflict(enrollmentId, key, payloadHash, ct);
            return resolved ?? ToDto(open);
        }
        if (open is not null) open.Abandon(now, Guid.NewGuid());
        var session = Session.Create(Guid.NewGuid(), enrollmentId, enrollment.CourseVersionId, lessonId, sessionMode,
            lesson.Title, lesson.InstructionText, key, payloadHash, DefaultPassThreshold, Guid.NewGuid(), now);
        repository.Add(session);
        repository.AddRequest(SessionStartRequest.Create(Guid.NewGuid(), enrollmentId, key, session.Id, payloadHash, now));
        try { await unitOfWork.CommitAsync(ct); }
        catch (UseCaseException ex) when (ex.Code == "learning.session_exists")
        {
            // A concurrent start committed first. The winner is returned
            // only when its mode matches this request (P-02); a different
            // mode is a 409, the same as the sequential flow. The loser's
            // key is recorded against the winner before returning 200, so
            // retrying that key later returns the same session instead of
            // creating a new one after a restart.
            var winner = await repository.FindOpenAsync(enrollmentId, lessonId, ct);
            if (winner is null) throw;
            if (winner.Mode != sessionMode)
                throw new UseCaseException(409, "learning.session_mode_conflict", "An open session for this lesson uses a different mode. Resume it or start over.",
                    new Dictionary<string, object?> { ["existingMode"] = winner.Mode.ToString() });
            winner.AutoPauseIfIdle(clock.GetUtcNow(), Guid.NewGuid());
            repository.AddRequest(SessionStartRequest.Create(Guid.NewGuid(), enrollmentId, key, winner.Id, payloadHash, now));
            var resolved = await CommitResolvingKeyConflict(enrollmentId, key, payloadHash, ct);
            return resolved ?? ToDto(winner);
        }
        catch (UseCaseException ex) when (ex.Code == "learning.request_key_conflict")
        {
            return await ResolveKeyConflict(enrollmentId, key, payloadHash, ct);
        }
        return ToDto(session);
    }

    public async Task<SessionDto> GetAsync(Actor actor, Guid sessionId, CancellationToken ct)
    {
        return await ObserveAsync(await GetOwnedAsync(actor, sessionId, ct), ct);
    }

    public Task<SessionDto> PauseAsync(Actor actor, Guid sessionId, Guid revision, CancellationToken ct) =>
        TransitionAsync(actor, sessionId, revision, false, ct);

    public Task<SessionDto> ResumeAsync(Actor actor, Guid sessionId, Guid revision, CancellationToken ct) =>
        TransitionAsync(actor, sessionId, revision, true, ct);

    private async Task<SessionDto> TransitionAsync(
        Actor actor, Guid sessionId, Guid revision, bool resume, CancellationToken ct)
    {
        var session = await GetOwnedAsync(actor, sessionId, ct);
        if (!session.IsOpen)
            throw new UseCaseException(409, "learning.session_not_open", "Only an open session can change state.");
        if (revision == Guid.Empty)
            throw new UseCaseException(400, "learning.invalid_revision", "Session revision is required.");
        if (session.Revision != revision)
            throw new UseCaseException(409, "learning.session_concurrent_update", "Refresh the session and retry.");
        var now = clock.GetUtcNow();
        var changed = resume ? session.Resume(now, Guid.NewGuid()) : session.Pause(now, Guid.NewGuid());
        if (changed) await unitOfWork.CommitAsync(ct);
        return ToDto(session);
    }

    private async Task<Session> GetOwnedAsync(Actor actor, Guid sessionId, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        var owned = sessionId == Guid.Empty ? null : await queries.GetAsync(sessionId, actor.Id, ct);
        if (owned is null)
            throw new UseCaseException(404, "content.not_found", "Session not found.");
        return await repository.FindByIdAsync(sessionId, ct)
            ?? throw new UseCaseException(404, "content.not_found", "Session not found.");
    }

    private async Task<SessionDto> ObserveAsync(Session session, CancellationToken ct)
    {
        if (session.AutoPauseIfIdle(clock.GetUtcNow(), Guid.NewGuid()))
            await unitOfWork.CommitAsync(ct);
        return ToDto(session);
    }

    // A request-key conflict means a concurrent request with the same key
    // committed first. Re-read its recorded answer: same payload returns
    // that session, a different payload is a 409. Null means the commit
    // succeeded and the caller keeps its own result.
    private async Task<SessionDto?> CommitResolvingKeyConflict(Guid enrollmentId, string key, string payloadHash, CancellationToken ct)
    {
        try { await unitOfWork.CommitAsync(ct); }
        catch (UseCaseException ex) when (ex.Code == "learning.request_key_conflict")
        {
            return await ResolveKeyConflict(enrollmentId, key, payloadHash, ct);
        }
        return null;
    }

    private async Task<SessionDto> ResolveKeyConflict(Guid enrollmentId, string key, string payloadHash, CancellationToken ct)
    {
        var recorded = await repository.FindRequestAsync(enrollmentId, key, ct);
        if (recorded is not null)
        {
            if (recorded.PayloadHash != payloadHash)
                throw new UseCaseException(409, "learning.conflicting_request", "The same request key was used with a different lesson, mode or restart choice.");
            var answered = await repository.FindByIdAsync(recorded.SessionId, ct);
            if (answered is not null) return await ObserveAsync(answered, ct);
        }
        throw new UseCaseException(409, "learning.request_key_conflict", "The same request key was used concurrently.");
    }

    // Strict names only: Enum.TryParse would also accept "0" and "1".
    private static bool TryParseMode(string? mode, out SessionMode parsed)
    {
        parsed = SessionMode.Study;
        if (string.IsNullOrWhiteSpace(mode)) return false;
        var name = mode.Trim();
        if (name.Equals("Study", StringComparison.OrdinalIgnoreCase)) { parsed = SessionMode.Study; return true; }
        if (name.Equals("Practice", StringComparison.OrdinalIgnoreCase)) { parsed = SessionMode.Practice; return true; }
        if (name.Equals("Test", StringComparison.OrdinalIgnoreCase)) { parsed = SessionMode.Test; return true; }
        return false;
    }

    private static string ComputeHash(Guid lessonId, SessionMode mode, bool forceNew) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{lessonId:D}|{mode}|{forceNew}"))).ToLowerInvariant();

    private static SessionDto ToDto(Session session) => new(
        session.Id, session.EnrollmentId, session.CourseVersionId, session.LessonId,
        session.LessonTitle, session.LessonInstruction, session.Mode.ToString(), session.Status.ToString(),
        session.Cursor, session.EffectivePassThreshold, session.ThresholdSource.ToString(),
        session.StartedAt, session.LastActivityAt, session.PausedAt, session.Revision);
}
