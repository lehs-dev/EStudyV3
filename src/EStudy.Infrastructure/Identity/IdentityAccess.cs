using EStudy.Application.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace EStudy.Infrastructure.Identity;

internal sealed class IdentityAccess(UserManager<IdentityUser<Guid>> users, SignInManager<IdentityUser<Guid>> signIn, RoleManager<IdentityRole<Guid>> roles, StudyDbContext db) : IIdentityAccess
{
    public async Task<bool> LoginAsync(string email, string password, bool rememberMe, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var user = await users.FindByEmailAsync(email);
        if (user is null || !user.EmailConfirmed) return false;
        var state = await db.AccountStates.FindAsync([user.Id], ct);
        if (state is not null && (state.IsSuspended || state.ActivationState != "Active" || state.AccountKind == "Teacher")) return false;
        var result = await signIn.PasswordSignInAsync(user, password, isPersistent: rememberMe, lockoutOnFailure: true);
        return result.Succeeded;
    }
    public async Task LogoutAsync(CancellationToken ct) { ct.ThrowIfCancellationRequested(); await signIn.SignOutAsync(); }
    public async Task<Actor?> GetActorAsync(Guid userId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || !user.EmailConfirmed || await users.IsLockedOutAsync(user)) return null;
        var state = await db.AccountStates.FindAsync([user.Id], ct);
        if (state is not null && (state.IsSuspended || state.ActivationState != "Active" || state.AccountKind == "Teacher")) return null;
        var permissions = new HashSet<string>(StringComparer.Ordinal);
        foreach (var roleName in await users.GetRolesAsync(user))
        {
            var role = await roles.FindByNameAsync(roleName);
            if (role is null) continue;
            foreach (var claim in await roles.GetClaimsAsync(role))
                if (claim.Type == "permission" && Permissions.IsRuntimeSupported(claim.Value)) permissions.Add(claim.Value);
        }
        return new Actor(userId, permissions);
    }
}
