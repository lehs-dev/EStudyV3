using EStudy.Application.Common;
using EStudy.Application.Learning;
using EStudy.Domain.Content;
using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class LessonCompletionStore(StudyDbContext db, IUnitOfWork unitOfWork, StudyDayStore studyDays) : ILessonCompletionUnitOfWork
{
    public async Task CommitAsync(Guid learnerId, Session completed, ObservedStudyInterval? interval, CancellationToken ct)
    {
        if (completed.Status != SessionStatus.Completed || completed.CompletedAt is not { } at || completed.Completion is null)
            throw new InvalidOperationException("A finalized session is required.");

        await using var transaction = await studyDays.BeginAsync(learnerId, ct);
        if (interval is not null) await studyDays.StageIntervalAsync(learnerId, interval, at, ct);
        var day = await studyDays.StageDayAsync(learnerId, at, ct);
        day.QualifyFromCompletion(completed.Id, at);

        var logicalLessonId = await db.Set<Lesson>().AsNoTracking().Where(lesson => lesson.Id == completed.LessonId
                && EF.Property<Guid>(lesson, "CourseVersionId") == completed.CourseVersionId)
            .Select(lesson => lesson.LogicalId).SingleOrDefaultAsync(ct);
        if (logicalLessonId is { } knownId && knownId != Guid.Empty)
            await StageLessonAwardsAsync(learnerId, completed, at, knownId, ct);

        await unitOfWork.CommitAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private async Task StageLessonAwardsAsync(Guid learnerId, Session completed, DateTimeOffset at,
        Guid logicalLessonId, CancellationToken ct)
    {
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
    }
}
