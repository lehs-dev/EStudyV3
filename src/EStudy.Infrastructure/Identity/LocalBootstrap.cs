using System.Security.Claims;
using EStudy.Application.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Identity;

// Explicit, local-only command. Existing registered accounts only; never run on a shared DB.
public static class LocalBootstrap
{
    public static async Task RunAsync(IServiceProvider services, string creatorEmail, string adminEmail, string? emergencyAdminEmail, string? teacherReviewAdminEmail = null)
    {
        if (string.Equals(creatorEmail, adminEmail, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Use two different accounts.");
        if (emergencyAdminEmail is not null && (string.Equals(emergencyAdminEmail, creatorEmail, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(emergencyAdminEmail, adminEmail, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Use a distinct account for local emergency takedown.");
        if (teacherReviewAdminEmail is not null && new[] { creatorEmail, adminEmail, emergencyAdminEmail }.Any(email =>
            string.Equals(email, teacherReviewAdminEmail, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Use a distinct account for local Teacher application review.");
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<StudyDbContext>();
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(db, CancellationToken.None);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser<Guid>>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var creator = await users.FindByEmailAsync(creatorEmail) ?? throw new InvalidOperationException("Register the creator account first.");
        var admin = await users.FindByEmailAsync(adminEmail) ?? throw new InvalidOperationException("Register the admin account first.");
        var emergencyAdmin = emergencyAdminEmail is null ? null : await users.FindByEmailAsync(emergencyAdminEmail)
            ?? throw new InvalidOperationException("Register the emergency admin account first.");
        var teacherReviewer = teacherReviewAdminEmail is null ? null : await users.FindByEmailAsync(teacherReviewAdminEmail)
            ?? throw new InvalidOperationException("Register the local Teacher application reviewer first.");
        await EnsureRole("Creator", [Permissions.Create]);
        await EnsureRole("ContentAdmin", [Permissions.AdminAccess, Permissions.Review, Permissions.Approve, Permissions.Publish]);
        if (!await users.IsInRoleAsync(creator, "Creator")) Check(await users.AddToRoleAsync(creator, "Creator"));
        if (!await users.IsInRoleAsync(admin, "ContentAdmin")) Check(await users.AddToRoleAsync(admin, "ContentAdmin"));
        if (emergencyAdmin is not null)
        {
            await EnsureRole("EmergencyContentAdmin", [Permissions.AdminAccess, Permissions.Unpublish]);
            if (!await users.IsInRoleAsync(emergencyAdmin, "EmergencyContentAdmin"))
                Check(await users.AddToRoleAsync(emergencyAdmin, "EmergencyContentAdmin"));
        }
        if (teacherReviewer is not null)
        {
            await EnsureRole("TeacherApplicationReviewer", [Permissions.AdminAccess, Permissions.TeacherApplicationReview]);
            if (!await users.IsInRoleAsync(teacherReviewer, "TeacherApplicationReviewer"))
                Check(await users.AddToRoleAsync(teacherReviewer, "TeacherApplicationReviewer"));
        }
        await tx.CommitAsync();
        async Task EnsureRole(string name, string[] codes)
        {
            var role = await roles.FindByNameAsync(name);
            if (role is null) { role = new IdentityRole<Guid>(name) { Id = Guid.NewGuid() }; Check(await roles.CreateAsync(role)); }
            var claims = await roles.GetClaimsAsync(role);
            foreach (var code in codes)
                if (!claims.Any(c => c.Type == "permission" && c.Value == code)) Check(await roles.AddClaimAsync(role, new Claim("permission", code)));
        }
        static void Check(IdentityResult result)
        { if (!result.Succeeded) throw new InvalidOperationException("Local role setup failed: " + string.Join(", ", result.Errors.Select(e => e.Code))); }
    }
}