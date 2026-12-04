using EStudy.Application.Common;
using EStudy.Application.Learning;
using EStudy.Domain.Content;
using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class LessonCompletionStore(StudyDbContext db, IUnitOfWork unitOfWork) : ILessonCompletionUnitOfWork
{
    public async Task CommitAsync(Guid learnerId, Session completed, CancellationToken ct)
    {
        if (completed.Status != SessionStatus.Completed || completed.CompletedAt is not { } at || completed.Completion is null)
            throw new InvalidOperationException("A finalized session is required.");

        var logicalId = await db.Set<Lesson>().AsNoTracking().Where(lesson => lesson.Id == completed.LessonId
                && EF.Property<Guid>(lesson, "CourseVersionId") == completed.CourseVersionId)
            .Select(lesson => lesson.LogicalId).SingleOrDefaultAsync(ct);
        if (logicalId is not { } logicalLessonId || logicalLessonId == Guid.Empty)
        {
            await unitOfWork.CommitAsync(ct);
            return;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var resource = $"EStudy:LessonXp:{learnerId:D}:{logicalLessonId:D}";
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = {resource}, @LockMode = N'Exclusive',
                    @LockOwner = N'Transaction', @LockTimeout = 15000;
                IF @result < 0 THROW 51071, 'Could not lock the lesson XP source.', 1;
                """, ct);
        }
        catch (SqlException ex) when (ex.Number == 51071)
        {
            throw new UseCaseException(409, "engagement.source_busy", "Lesson progress is busy. Refresh and retry.");
        }

        var history = from session in db.Sessions.AsNoTracking()
                      join enrollment in db.Enrollments.AsNoTracking() on session.EnrollmentId equals enrollment.Id
                      join lesson in db.Set<Lesson>().AsNoTracking() on session.LessonId equals lesson.Id
                      where enrollment.UserId == learnerId && session.CourseVersionId == enrollment.CourseVersionId
                          && EF.Property<Guid>(lesson, "CourseVersionId") == session.CourseVersionId
                          && lesson.LogicalId == logicalLessonId && session.Status == SessionStatus.Completed
                          && session.Completion != null
                      select session;

        // Prior completions establish first-use eligibility without creating backdated grants.
        if (!await history.AnyAsync(ct))
            db.Set<XpLedgerEntry>().Add(new(learnerId, XpGrant.LessonCompleted(logicalLessonId), completed.Id, at));
        if (XpGrant.LessonPerfect(logicalLessonId, completed.IsPerfect) is { } perfect &&
            !await history.AnyAsync(session => session.Completion!.MaxPoints > 0
                && session.Completion.EarnedPoints == session.Completion.MaxPoints
                && !db.Set<SessionAssistance>().Any(assistance => assistance.SessionId == session.Id && assistance.Kind == AssistanceKind.Reveal), ct))
            db.Set<XpLedgerEntry>().Add(new(learnerId, perfect, completed.Id, at));

        await unitOfWork.CommitAsync(ct);
        await transaction.CommitAsync(ct);
    }
}
