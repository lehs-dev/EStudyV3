using EStudy.Application.Learning;
using EStudy.Domain.Learning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class SessionStore(StudyDbContext db) : ISessionRepository, ISessionQueries
{
    public Task<Session?> FindOpenAsync(Guid enrollmentId, Guid lessonId, CancellationToken ct) =>
        db.Sessions.SingleOrDefaultAsync(
            s => s.EnrollmentId == enrollmentId && s.LessonId == lessonId && s.EndedAt == null, ct);

    public Task<Session?> FindByIdAsync(Guid sessionId, CancellationToken ct) =>
        db.Sessions.SingleOrDefaultAsync(s => s.Id == sessionId, ct);

    public Task<SessionStartRequest?> FindRequestAsync(Guid enrollmentId, string requestKey, CancellationToken ct) =>
        db.SessionStartRequests.AsNoTracking()
            .SingleOrDefaultAsync(r => r.EnrollmentId == enrollmentId && r.RequestKey == requestKey, ct);

    public void Add(Session session) => db.Sessions.Add(session);
    public void AddRequest(SessionStartRequest request) => db.SessionStartRequests.Add(request);

    public async Task<SessionDto?> GetAsync(Guid sessionId, Guid userId, CancellationToken ct) =>
        await db.Sessions.AsNoTracking().Where(s => s.Id == sessionId)
            .Join(db.Enrollments.AsNoTracking(),
                session => session.EnrollmentId,
                enrollment => enrollment.Id,
                (session, enrollment) => new { session, enrollment.UserId })
            .Where(x => x.UserId == userId)
            .Select(x => new SessionDto(
                x.session.Id, x.session.EnrollmentId, x.session.CourseVersionId, x.session.LessonId,
                x.session.LessonTitle, x.session.LessonInstruction, x.session.Mode.ToString(),
                x.session.Status.ToString(), x.session.Cursor, x.session.EffectivePassThreshold,
                x.session.ThresholdSource.ToString(), x.session.StartedAt, x.session.LastActivityAt,
                x.session.PausedAt, x.session.Revision))
            .SingleOrDefaultAsync(ct);
}
