using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

public sealed record EnrollmentDto(Guid Id, Guid CourseVersionId, Guid CourseId, string Title, string Level, string Status, DateTimeOffset EnrolledAt);

public interface IEnrollmentRepository
{
    Task<Enrollment?> FindAsync(Guid userId, Guid courseVersionId, CancellationToken ct);
    Task<Enrollment?> FindByIdAsync(Guid enrollmentId, CancellationToken ct);
    void Add(Enrollment enrollment);
}

public interface IEnrollmentQueries
{
    Task<IReadOnlyList<EnrollmentDto>> ListAsync(Guid userId, CancellationToken ct);
}

public sealed class EnrollmentUseCases(
    IEnrollmentRepository repository,
    IEnrollmentQueries queries,
    ICourseRepository courses,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    LearnerOnboarding onboarding)
{
    // UC-05 (FR-04, BR-019): any signed-in Learner may enroll in a
    // Published version. Enrolling twice returns the same enrollment
    // (200, no second row, no second commit). Missing or unpublished
    // versions return 404 so their existence is not leaked. A concurrent
    // enroll that loses the unique-key race returns the enrollment the
    // winner created instead of failing.
    public async Task<EnrollmentDto> EnrollAsync(Actor actor, Guid courseVersionId, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        var version = courseVersionId == Guid.Empty
            ? null
            : await courses.FindAsync(courseVersionId, ct);
        if (version is null || version.Status != PublicationStatus.Published || version.PublishedAt is null || !version.HasIndependentApproval())
            throw new UseCaseException(404, "content.not_found", "Course not found.");
        var existing = await repository.FindAsync(actor.Id, courseVersionId, ct);
        if (existing is not null) return ToDto(existing, version);
        var enrollment = Enrollment.Create(Guid.NewGuid(), actor.Id, courseVersionId, Guid.NewGuid(), clock.GetUtcNow());
        repository.Add(enrollment);
        try { await unitOfWork.CommitAsync(ct); }
        catch (UseCaseException ex) when (ex.Code == "learning.enrollment_exists")
        {
            var winner = await repository.FindAsync(actor.Id, courseVersionId, ct);
            if (winner is not null) return ToDto(winner, version);
            throw;
        }
        return ToDto(enrollment, version);
    }

    public async Task<IReadOnlyList<EnrollmentDto>> ListAsync(Actor actor, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        return await queries.ListAsync(actor.Id, ct);
    }

    private static EnrollmentDto ToDto(Enrollment enrollment, CourseVersion version) => new(
        enrollment.Id, enrollment.CourseVersionId, version.CourseId, version.Title,
        version.Level.ToString(), enrollment.Status.ToString(), enrollment.EnrolledAt);
}
