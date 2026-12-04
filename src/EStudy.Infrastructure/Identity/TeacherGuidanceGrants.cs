using System.Text.Json;
using EStudy.Application.Identity;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EStudy.Infrastructure.Identity;

internal static class TeacherGuidanceGrants
{
    internal const string Version = "tg02/v1";
    internal static readonly string[] Template = [Permissions.ManageOwnTeacherProfile, Permissions.ManageOwnTeacherOffering, Permissions.ManageOwnTeacherRelationships];
    private const string Action = "identity.bootstrap.upgrade.tg02.v1";
    internal const string TemplateCreated = "teachers.role.template.tg02.v1";

    internal static async Task UpgradeAsync(IServiceProvider services, string database, string reason, CancellationToken ct)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<StudyDbContext>();
        var connection = new SqlConnectionStringBuilder(db.Database.GetConnectionString());
        reason = reason?.Trim() ?? "";
        if (!sp.GetRequiredService<IHostEnvironment>().IsDevelopment() ||
            connection.DataSource.Split(',')[0] is not ("localhost" or "127.0.0.1") ||
            !connection.InitialCatalog.StartsWith("EStudy", StringComparison.Ordinal) ||
            database != connection.InitialCatalog || reason.Length is < 1 or > 500) throw Invalid();
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(db, ct);
        var audits = db.Set<GovernanceAuditLog>();
        var initial = await audits.AsNoTracking().SingleOrDefaultAsync(a => a.Action == ControlledGovernanceBootstrap.Action, ct) ?? throw Invalid();
        if (await audits.AnyAsync(a => a.Action == Action, ct)) { await tx.CommitAsync(ct); return; }
        using var details = JsonDocument.Parse(initial.SafeDetails!);
        var adminRoleId = details.RootElement.GetProperty("roleId").GetGuid();
        var target = initial.TargetId ?? throw Invalid();
        var normalizer = sp.GetRequiredService<ILookupNormalizer>();
        if (!await db.Roles.AnyAsync(r => r.Id == adminRoleId && r.NormalizedName == normalizer.NormalizeName("ControlledInitialAdministrator"), ct)) throw Invalid();
        if (!await db.UserRoles.AnyAsync(m => m.UserId == target && m.RoleId == adminRoleId, ct) ||
            await db.UserRoles.AnyAsync(m => m.RoleId == adminRoleId && m.UserId != target, ct) ||
            !await db.Set<RoleGovernanceState>().AnyAsync(s => s.RoleId == adminRoleId && s.ArchivedAt == null, ct) ||
            !await db.AccountStates.AnyAsync(s => s.UserId == target && s.AccountKind == "Learner" && s.ActivationState == "Active" && !s.IsSuspended, ct) ||
            !await db.Users.AnyAsync(u => u.Id == target && u.EmailConfirmed && u.PasswordHash != null, ct))
            throw Invalid();
        var current = await CurrentIdentityGrants.ReadGovernanceAsync(db, target, ct);
        if (!GovernancePolicy.HasSuperAdminCapabilities(current) || !current.Contains(Permissions.TeacherProfileReview)) throw Invalid();
        var role = await db.Roles.SingleOrDefaultAsync(r => r.NormalizedName == normalizer.NormalizeName(TeacherPartnershipStore.TeacherRole), ct);
        var changed = new List<string>();
        var affected = new List<Guid>();
        if (role is not null)
        {
            var legacy = await db.RoleClaims.Where(c => c.RoleId == role.Id).ToArrayAsync(ct);
            var grants = await db.Set<GovernedRoleGrant>().Where(g => g.RoleId == role.Id).ToArrayAsync(ct);
            var codes = grants.Select(g => g.PermissionCode).ToHashSet(StringComparer.Ordinal);
            if (legacy.Length != 1 || legacy[0].ClaimType != "permission" || legacy[0].ClaimValue != Permissions.Create ||
                !(codes.SetEquals(Template) || codes.SetEquals([Permissions.ManageOwnTeacherProfile])) ||
                !await db.Set<RoleGovernanceState>().AnyAsync(s => s.RoleId == role.Id && s.ArchivedAt == null, ct) ||
                !await db.UserRoles.AnyAsync(m => m.RoleId == role.Id, ct) ||
                await db.UserRoles.AnyAsync(m => m.RoleId == role.Id &&
                    (!db.AccountStates.Any(s => s.UserId == m.UserId && s.AccountKind == "Teacher") ||
                     !db.Set<TeacherDecisionReceipt>().Any(r => r.TeacherId == m.UserId) ||
                     !db.Set<TeacherAccountLink>().Any(l => l.TeacherId == m.UserId)), ct)) throw Invalid();
            // A role created with the TG02 template must never be repaired by this upgrade.
            if (!codes.SetEquals(Template) && await audits.AnyAsync(a => a.Action == TemplateCreated && a.TargetId == role.Id, ct)) throw Invalid();
            var now = sp.GetRequiredService<TimeProvider>().GetUtcNow();
            foreach (var code in Template.Where(code => !codes.Contains(code)))
            {
                db.Set<GovernedRoleGrant>().Add(new(role.Id, code, target, now));
                changed.Add(code);
            }
            if (changed.Count > 0)
            {
                role.ConcurrencyStamp = Guid.NewGuid().ToString("D");
                affected = await db.UserRoles.Where(m => m.RoleId == role.Id).Select(m => m.UserId).ToListAsync(ct);
                await AuthorizationEpochs.AdvanceAsync(db, affected, ct);
            }
        }
        audits.Add(new(null, Action, "Role", role?.Id ?? adminRoleId, sp.GetRequiredService<TimeProvider>().GetUtcNow(), Guid.NewGuid(),
            new { version = Version, database, reason, changed, affectedAccounts = affected.Count }));
        await db.SaveChangesAsync(ct);
        await sp.GetRequiredService<GovernanceAuthority>().RequireLastEligibleAsync(ct);
        await tx.CommitAsync(ct);
    }
    private static InvalidOperationException Invalid() => new("Managed TG-01 template, eligible controlled installation and explicit local upgrade required.");
}
