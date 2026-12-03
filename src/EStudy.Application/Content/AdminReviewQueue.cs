using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Content;

namespace EStudy.Application.Content;

public sealed record AdminReviewQueueItem(Guid CourseVersionId, Guid CourseId, int VersionNumber,
    string Title, string Level, string Status, Guid Revision, Guid? ReviewRequestId, int? Round, string Provenance);
public sealed record AdminReviewQueuePage(IReadOnlyList<AdminReviewQueueItem> Items, int Total, int Page, int PageSize, int TotalPages);
public sealed record AdminReviewDetail(AdminReviewQueueItem Item, CourseDto Content, Guid? ReviewerId);
public sealed record AdminReviewQueueFilter(PublicationStatus? Status, int Page, int PageSize);

public interface IAdminReviewQueries
{
    Task<AdminReviewQueuePage> ListAsync(AdminReviewQueueFilter filter, CancellationToken ct);
    Task<AdminReviewDetail?> DetailAsync(Guid versionId, CancellationToken ct);
}

// UC-26 is a query-only use case. No repository or unit of work is available here.
// The M0 contract grants global review access; assignment is not yet a runtime policy.
public sealed class AdminReviewQueue(IAdminReviewQueries queries)
{
    public async Task<AdminReviewQueuePage> ListAsync(Actor actor, string? status, int page, int pageSize, CancellationToken ct)
    {
        RequireReview(actor);
        if (page < 1 || page > 1000000 || pageSize < 1 || pageSize > 50)
            throw new UseCaseException(400, "content.invalid_pagination", "Page must be 1–1000000 and page size 1–50.");
        PublicationStatus? filter = status switch
        {
            null => null,
            "InReview" => PublicationStatus.InReview,
            "Approved" => PublicationStatus.Approved,
            _ => throw new UseCaseException(400, "content.invalid_review_status", "Choose InReview or Approved.")
        };
        return await queries.ListAsync(new AdminReviewQueueFilter(filter, page, pageSize), ct);
    }

    public async Task<AdminReviewDetail> DetailAsync(Actor actor, Guid versionId, Guid revision, CancellationToken ct)
    {
        RequireReview(actor);
        var detail = await queries.DetailAsync(versionId, ct)
            ?? throw new UseCaseException(404, "content.not_found", "Course not found.");
        // M0 has no durable review round. A revision is a freshness guard only,
        // never a synthetic review request identifier or historical snapshot.
        if (revision != detail.Item.Revision)
            throw new UseCaseException(409, "content.stale_revision", "Refresh the review queue.");
        return detail;
    }

    private static void RequireReview(Actor actor)
    {
        if (!actor.Has(Permissions.AdminAccess) || !actor.Has(Permissions.Review))
            throw new UseCaseException(403, "access.denied", "Permission denied.");
    }
}
