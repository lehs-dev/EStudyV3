using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal static class AuthorizationEpochs
{
    internal static async Task<long> ReadAsync(StudyDbContext db, Guid userId, CancellationToken ct) =>
        await db.Set<AccountGovernanceState>().AsNoTracking().Where(s => s.UserId == userId)
            .Select(s => (long?)s.AuthorizationEpoch).SingleOrDefaultAsync(ct) ?? 0;

    // Caller holds the shared governance lock and owns SaveChanges/commit.
    internal static async Task AdvanceAsync(StudyDbContext db, IEnumerable<Guid> users, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Authorization epoch requires the governance transaction.");
        var states = db.Set<AccountGovernanceState>();
        foreach (var batch in users.Distinct().OrderBy(id => id).Chunk(128))
        {
            var existing = await states.Where(s => batch.Contains(s.UserId)).ToDictionaryAsync(s => s.UserId, ct);
            foreach (var id in batch)
            {
                if (!existing.TryGetValue(id, out var state))
                {
                    state = states.Local.FirstOrDefault(s => s.UserId == id);
                    if (state is null)
                    {
                        state = new AccountGovernanceState(id);
                        states.Add(state);
                    }
                }
                state.Advance();
            }
        }
    }
}
