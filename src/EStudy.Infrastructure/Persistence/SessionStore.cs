using EStudy.Application.Learning;
using EStudy.Domain.Learning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class SessionStore(StudyDbContext db) : ISessionRepository, ISessionQueries
{
    public Task<Session?> FindOpenAsync(Guid enrollmentId, Guid lessonId, CancellationToken ct) =>
        db.Sessions.Include(s => s.Activities).Include(s => s.AnswerSubmissions).Include(s => s.Assistance).Include(s => s.Completion).AsSingleQuery().SingleOrDefaultAsync(
            s => s.EnrollmentId == enrollmentId && s.LessonId == lessonId && s.EndedAt == null, ct);

    public Task<Session?> FindByIdAsync(Guid sessionId, CancellationToken ct) =>
        db.Sessions.Include(s => s.Activities).Include(s => s.AnswerSubmissions).Include(s => s.Assistance).Include(s => s.Completion)
            .AsSingleQuery().SingleOrDefaultAsync(s => s.Id == sessionId, ct);

    public Task<SessionStartRequest?> FindRequestAsync(Guid enrollmentId, string requestKey, CancellationToken ct) =>
        db.SessionStartRequests.AsNoTracking()
            .SingleOrDefaultAsync(r => r.EnrollmentId == enrollmentId && r.RequestKey == requestKey, ct);

    public void Add(Session session) => db.Sessions.Add(session);
    public void AddRequest(SessionStartRequest request) => db.SessionStartRequests.Add(request);

    public async Task<SessionDto?> GetAsync(Guid sessionId, Guid userId, CancellationToken ct)
    {
        var session = await db.Sessions.AsNoTracking()
            .Where(s => s.Id == sessionId && db.Enrollments.Any(e => e.Id == s.EnrollmentId && e.UserId == userId))
            .Include(s => s.Activities).Include(s => s.AnswerSubmissions).Include(s => s.Assistance).AsSingleQuery().SingleOrDefaultAsync(ct);
        return session is null ? null : SessionDto.FromSession(session);
    }
}
