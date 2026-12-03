using EStudy.Application.Learning;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class ProgressStore(StudyDbContext db) : IProgressQueries
{
    private IQueryable<Session> CompletedSessions =>
        db.Sessions.AsNoTracking().Where(s => s.Status == SessionStatus.Completed && s.Completion != null);

    public async Task<IReadOnlyList<ProgressEnrollmentDto>> EnrollmentsAsync(Guid userId, int offset, int take, CancellationToken ct)
    {
        var completed = CompletedSessions;
        var rows = await (
            from enrollment in db.Enrollments.AsNoTracking()
            join version in db.CourseVersions.AsNoTracking() on enrollment.CourseVersionId equals version.Id
            where enrollment.UserId == userId
            orderby enrollment.EnrolledAt descending, enrollment.Id
            select new
            {
                enrollment.Id, version.CourseId, enrollment.CourseVersionId, version.Number, version.Title,
                Total = version.Lessons.Count,
                Completed = completed.Where(s => s.EnrollmentId == enrollment.Id).Select(s => s.LessonId).Distinct().Count(),
                Passed = completed.Where(s => s.EnrollmentId == enrollment.Id && s.Completion!.Passed == true)
                    .Select(s => s.LessonId).Distinct().Count(),
                enrollment.EnrolledAt
            }).Skip(offset).Take(take).ToListAsync(ct);
        return rows.Select(r => new ProgressEnrollmentDto(r.Id, r.CourseId, r.CourseVersionId, r.Number, r.Title,
            r.Total, r.Completed, r.Passed, r.Total == 0 ? 0 : 100m * r.Completed / r.Total, r.EnrolledAt)).ToArray();
    }

    public async Task<IReadOnlyList<ProgressLessonDto>?> LessonsAsync(Guid userId, Guid enrollmentId, int offset, int take,
        CancellationToken ct)
    {
        var enrollment = await OwnedEnrollmentAsync(userId, enrollmentId, ct);
        if (enrollment is null) return null;
        var completed = CompletedSessions.Where(s => s.EnrollmentId == enrollmentId);
        return await (
            from lesson in db.Set<Lesson>().AsNoTracking()
            join section in db.Set<Section>().AsNoTracking() on lesson.SectionId equals section.Id
            where EF.Property<Guid>(lesson, "CourseVersionId") == enrollment.CourseVersionId
            orderby section.Position, lesson.Position, lesson.Id
            let facts = completed.Where(s => s.LessonId == lesson.Id)
            select new ProgressLessonDto(lesson.Id, lesson.Title, section.Position, lesson.Position,
                facts.Any(), facts.Any(s => s.Completion!.Passed == true), facts.Max(s => s.Completion!.ScorePercent),
                facts.OrderByDescending(s => s.CompletedAt).ThenBy(s => s.Id).Select(s => (Guid?)s.Id).FirstOrDefault(),
                facts.Min(s => s.CompletedAt))).Skip(offset).Take(take).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ProgressActivityDto>?> ActivityAsync(Guid userId, Guid enrollmentId, int offset, int take,
        CancellationToken ct)
    {
        if (await OwnedEnrollmentAsync(userId, enrollmentId, ct) is null) return null;
        return await CompletedSessions.Where(s => s.EnrollmentId == enrollmentId)
            .OrderByDescending(s => s.CompletedAt).ThenBy(s => s.Id).Skip(offset).Take(take)
            .Select(s => new ProgressActivityDto(s.Id, s.CourseVersionId, s.LessonId, s.LessonTitle, s.Mode.ToString(),
                s.Completion!.EarnedPoints, s.Completion.MaxPoints, s.Completion.ScorePercent, s.Completion.Passed,
                s.EffectivePassThreshold, s.CompletedAt!.Value)).ToListAsync(ct);
    }

    private Task<Enrollment?> OwnedEnrollmentAsync(Guid userId, Guid enrollmentId, CancellationToken ct) =>
        db.Enrollments.AsNoTracking().SingleOrDefaultAsync(e => e.Id == enrollmentId && e.UserId == userId, ct);
}
