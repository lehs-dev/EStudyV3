using EStudy.Application.Content;
using EStudy.Domain.Content;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class AdminReviewStore(StudyDbContext db) : IAdminReviewQueries
{
    private IQueryable<CourseVersion> Eligible() => db.CourseVersions.AsNoTracking()
        .Where(c => c.Status == PublicationStatus.InReview || c.Status == PublicationStatus.Approved);

    public async Task<AdminReviewQueuePage> ListAsync(AdminReviewQueueFilter filter, CancellationToken ct)
    {
        var query = Eligible();
        if (filter.Status.HasValue)
            query = query.Where(c => c.Status == filter.Status.Value);
        var total = await query.CountAsync(ct);
        // Order before Skip/Take; Id breaks ties even under case-insensitive SQL collation.
        var rows = await query.OrderBy(c => c.Title).ThenBy(c => c.Id)
            .Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize)
            .Select(c => new { c.Id, c.CourseId, c.Number, c.Title, c.Level, c.Status, c.Revision })
            .ToListAsync(ct);
        var items = rows.Select(c => new AdminReviewQueueItem(c.Id, c.CourseId, c.Number,
            c.Title, c.Level.ToString(), c.Status.ToString(), c.Revision, null, null, "LegacyVersion")).ToArray();
        var totalPages = total / filter.PageSize + (total % filter.PageSize == 0 ? 0 : 1);
        return new AdminReviewQueuePage(items, total, filter.Page, filter.PageSize, totalPages);
    }

    public async Task<AdminReviewDetail?> DetailAsync(Guid versionId, CancellationToken ct)
    {
        // Single SQL statement: the version revision and nested content come from
        // the same read. There is no historical content snapshot in M0.
        var version = await Eligible().Where(c => c.Id == versionId)
            .Include(c => c.Sections).ThenInclude(s => s.Lessons).ThenInclude(l => l.Blocks).ThenInclude(b => b.Exercise)
            .Include(c => c.Topics).AsSingleQuery().SingleOrDefaultAsync(ct);
        if (version is null) return null;
        var item = new AdminReviewQueueItem(version.Id, version.CourseId, version.Number,
            version.Title, version.Level.ToString(), version.Status.ToString(), version.Revision, null, null, "LegacyVersion");
        return new AdminReviewDetail(item, CourseUseCases.ToDto(version), version.ReviewerId);
    }
}
