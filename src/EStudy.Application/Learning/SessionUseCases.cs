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
    DateTimeOffset StartedAt, DateTimeOffset LastActivityAt);

public interface ISessionRepository
{
    // Open lookup is tracked: starting over abandons the session it finds.
    Task<Session?> FindOpenAsync(Guid enrollmentId, Guid lessonId, CancellationToken ct);
    Task<Session?> FindByRequestKeyAsync(Guid enrollmentId, string requestKey, CancellationToken ct);
    void Add(Session session);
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
    TimeProvider clock)
{
    // FR-05 default pass threshold, source Global: no per-course or
    // per-lesson override exists yet (CourseVersion has no threshold field).
    private const decimal DefaultPassThreshold = 80m;

    // UC-06 (FR-05, BR-019–020, BR-025): start a lesson session pinned to
    // the enrollment + lesson version. A retry with the same request key
    // returns the same session; the same key with a different lesson or
    // mode is a 409. An open session for the same enrollment + lesson is
    // resumed unless the learner explicitly starts over.
    public async Task<SessionDto> StartAsync(
        Actor actor, Guid enrollmentId, Guid lessonId, string mode, string requestKey, bool forceNew,
        CancellationToken ct)
    {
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
        var payloadHash = ComputeHash(lessonId, sessionMode);
        var byKey = await repository.FindByRequestKeyAsync(enrollmentId, key, ct);
        if (byKey is not null)
        {
            if (byKey.StartPayloadHash != payloadHash)
                throw new UseCaseException(409, "learning.conflicting_request", "The same request key was used with a different lesson or mode.");
            return ToDto(byKey);
        }
        var now = clock.GetUtcNow();
        var open = await repository.FindOpenAsync(enrollmentId, lessonId, ct);
        if (open is not null && !forceNew) return ToDto(open);
        if (open is not null) open.Abandon(now);
        var session = Session.Create(Guid.NewGuid(), enrollmentId, enrollment.CourseVersionId, lessonId, sessionMode,
            lesson.Title, lesson.Instruction, key, payloadHash, DefaultPassThreshold, Guid.NewGuid(), now);
        repository.Add(session);
        try { await unitOfWork.CommitAsync(ct); }
        catch (UseCaseException ex) when (ex.Code == "learning.session_exists")
        {
            var winner = await repository.FindOpenAsync(enrollmentId, lessonId, ct);
            if (winner is not null) return ToDto(winner);
            throw;
        }
        return ToDto(session);
    }

    public async Task<SessionDto> GetAsync(Actor actor, Guid sessionId, CancellationToken ct)
    {
        var dto = sessionId == Guid.Empty
            ? null
            : await queries.GetAsync(sessionId, actor.Id, ct);
        if (dto is null) throw new UseCaseException(404, "content.not_found", "Session not found.");
        return dto;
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

    private static string ComputeHash(Guid lessonId, SessionMode mode) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{lessonId:D}|{mode}"))).ToLowerInvariant();

    private static SessionDto ToDto(Session session) => new(
        session.Id, session.EnrollmentId, session.CourseVersionId, session.LessonId,
        session.LessonTitle, session.LessonInstruction, session.Mode.ToString(), session.Status.ToString(),
        session.Cursor, session.EffectivePassThreshold, session.ThresholdSource.ToString(),
        session.StartedAt, session.LastActivityAt);
}
