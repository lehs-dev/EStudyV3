using EStudy.Application.Governance;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

// Read-only adapter on existing tables. Deliberately not registered in DI:
// P-11 and the publication pointer contract still need owner approval.
internal sealed class CourseReviewEligibilityStore(StudyDbContext db) : ICourseReviewEligibility
{
    public Task<Guid?> ResolveVisibleCourseAsync(Guid versionId, CancellationToken ct) =>
        db.CourseVersions.AsNoTracking()
            .Where(version => version.Id == versionId && version.Status == PublicationStatus.Published)
            .Select(version => (Guid?)version.CourseId)
            .SingleOrDefaultAsync(ct);

    public Task<bool> HasActiveOrCompletedEnrollmentAsync(Guid userId, Guid courseId, CancellationToken ct) =>
        db.Enrollments.AsNoTracking()
            .Where(enrollment => enrollment.UserId == userId &&
                (enrollment.Status == EnrollmentStatus.Active || enrollment.Status == EnrollmentStatus.Completed))
            .Join(db.CourseVersions.AsNoTracking(),
                enrollment => enrollment.CourseVersionId, version => version.Id,
                (enrollment, version) => version.CourseId)
            .AnyAsync(id => id == courseId, ct);
}
