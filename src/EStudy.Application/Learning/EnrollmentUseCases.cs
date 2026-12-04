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
    LearnerOnboarding onboarding,
    ICoursePublications publications)
{
    // A new UC-05 enrollment pins the active publication. An existing
    // enrollment still replays after ordinary supersession.
    public async Task<EnrollmentDto> EnrollAsync(Actor actor, Guid courseVersionId, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        var version = courseVersionId == Guid.Empty
            ? null
            : await courses.FindAsync(courseVersionId, ct);
        if (version is null || version.Status != PublicationStatus.Published)
            throw new UseCaseException(404, "content.not_found", "Course not found.");
        var existing = await repository.FindAsync(actor.Id, courseVersionId, ct);
        if (existing is not null) return ToDto(existing, version);
        try
        {
            return await publications.InTransactionAsync(version.CourseId, PublicationLock.Shared, async () =>
            {
                var enrolled = await repository.FindAsync(actor.Id, courseVersionId, ct);
                if (enrolled is not null) return ToDto(enrolled, version);
                var active = await publications.FindActiveAsync(version.CourseId, ct);
                if (active?.Window.CourseVersionId != courseVersionId)
                    throw new UseCaseException(404, "content.not_found", "Course not found.");

                var enrollment = Enrollment.Create(Guid.NewGuid(), actor.Id, courseVersionId, Guid.NewGuid(), clock.GetUtcNow());
                repository.Add(enrollment);
                await unitOfWork.CommitAsync(ct);
                return ToDto(enrollment, version);
            }, ct);
        }
        catch (UseCaseException ex) when (ex.Code == "learning.enrollment_exists")
        {
            var winner = await repository.FindAsync(actor.Id, courseVersionId, ct);
            if (winner is not null) return ToDto(winner, version);
            throw;
        }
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
