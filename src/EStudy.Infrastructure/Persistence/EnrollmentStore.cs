using EStudy.Application.Learning;
using EStudy.Domain.Learning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class EnrollmentStore(StudyDbContext db) : IEnrollmentRepository, IEnrollmentQueries
{
    public Task<Enrollment?> FindAsync(Guid userId, Guid courseVersionId, CancellationToken ct) =>
        db.Enrollments.AsNoTracking()
            .SingleOrDefaultAsync(e => e.UserId == userId && e.CourseVersionId == courseVersionId, ct);

    public Task<Enrollment?> FindByIdAsync(Guid enrollmentId, CancellationToken ct) =>
        db.Enrollments.AsNoTracking().SingleOrDefaultAsync(e => e.Id == enrollmentId, ct);

    public void Add(Enrollment enrollment) => db.Enrollments.Add(enrollment);

    public async Task<IReadOnlyList<EnrollmentDto>> ListAsync(Guid userId, CancellationToken ct) =>
        await db.Enrollments.AsNoTracking().Where(e => e.UserId == userId)
            .OrderByDescending(e => e.EnrolledAt).ThenBy(e => e.Id)
            .Join(db.CourseVersions.AsNoTracking(),
                enrollment => enrollment.CourseVersionId,
                version => version.Id,
                (enrollment, version) => new EnrollmentDto(
                    enrollment.Id, enrollment.CourseVersionId, version.CourseId, version.Title,
                    version.Level.ToString(), enrollment.Status.ToString(), enrollment.EnrolledAt))
            .Take(50).ToListAsync(ct);
}
