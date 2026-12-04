using EStudy.Application.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

// Current starter role claims. Role lifecycle/active-state filtering will be
// added here when the governed role-state persistence is available.
internal static class CurrentIdentityGrants
{
    internal static async Task<IReadOnlySet<string>> ReadAsync(StudyDbContext db, Guid userId, CancellationToken ct)
    {
        var claims = await (from membership in db.UserRoles.AsNoTracking()
                            join role in db.Roles.AsNoTracking() on membership.RoleId equals role.Id
                            join claim in db.RoleClaims.AsNoTracking() on role.Id equals claim.RoleId
                            where membership.UserId == userId && claim.ClaimType == "permission"
                            select new { claim.ClaimType, claim.ClaimValue }).ToListAsync(ct);

        // SQL Server collation may be case-insensitive; the effective union is exact.
        return claims.Where(c => c.ClaimType == "permission" && Permissions.IsRuntimeSupported(c.ClaimValue))
            .Select(c => c.ClaimValue!).ToHashSet(StringComparer.Ordinal);
    }
}
