using EStudy.Application.Content;
using EStudy.Domain.Content;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class DraftPreviewReader(StudyDbContext db) : IDraftPreviewReader
{
    public Task<CourseVersion?> FindAsync(Guid id, CancellationToken ct) =>
        db.CourseVersions.AsNoTracking().AsSingleQuery()
            .Include(c => c.Lessons).ThenInclude(l => l.Blocks).ThenInclude(b => b.Exercise)
            .SingleOrDefaultAsync(c => c.Id == id, ct);
}
