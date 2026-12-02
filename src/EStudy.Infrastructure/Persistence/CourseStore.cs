using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Domain.Content;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class CourseStore(StudyDbContext db) : ICourseRepository, ICourseQueries, IUnitOfWork
{
    public Task<CourseVersion?> FindAsync(Guid id, CancellationToken ct) => db.CourseVersions.Include(c => c.Lessons).Include(c => c.Topics).SingleOrDefaultAsync(c => c.Id == id, ct);
    public void Add(CourseVersion version)
    {
        // Topics are predefined seed rows: attach them as unchanged so EF only
        // inserts the VersionTopics join rows, never duplicate Topic rows.
        foreach (var topic in version.Topics) db.Attach(topic);
        db.CourseVersions.Add(version);
    }
    public async Task CommitAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new UseCaseException(409, "content.concurrent_update", "Refresh the course and retry."); }
    }
    public async Task<IReadOnlyList<CatalogItem>> CatalogAsync(int page, CancellationToken ct)
    {
        var rows = await db.CourseVersions.AsNoTracking().Where(c => c.Status == PublicationStatus.Published)
            .OrderByDescending(c => c.PublishedAt).ThenBy(c => c.Id).Skip((page - 1) * 30).Take(30)
            .Select(c => new { c.Id, c.Title, c.Level, c.PublishedAt }).ToListAsync(ct);
        return rows.Select(c => new CatalogItem(c.Id, c.Title, c.Level.ToString(), c.PublishedAt)).ToArray();
    }
    public Task<IReadOnlyList<CourseDto>> OwnAsync(Guid authorId, CancellationToken ct) => ReadAsync(db.CourseVersions.Where(c => c.AuthorId == authorId), ct);
    public Task<IReadOnlyList<CourseDto>> PendingAsync(CancellationToken ct) => ReadAsync(db.CourseVersions.Where(c => c.Status == PublicationStatus.InReview || c.Status == PublicationStatus.Approved), ct);
    private static async Task<IReadOnlyList<CourseDto>> ReadAsync(IQueryable<CourseVersion> source, CancellationToken ct)
    {
        var rows = await source.AsNoTracking().OrderBy(c => c.Title).ThenBy(c => c.Id).Take(50).Include(c => c.Lessons).Include(c => c.Topics).ToListAsync(ct);
        return rows.Select(CourseUseCases.ToDto).ToArray();
    }
}
