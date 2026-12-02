using EStudy.Application.Identity;
using Microsoft.AspNetCore.Identity;

namespace EStudy.Infrastructure.Identity;

internal sealed class IdentityAccess(UserManager<IdentityUser<Guid>> users, SignInManager<IdentityUser<Guid>> signIn, RoleManager<IdentityRole<Guid>> roles) : IIdentityAccess
{
    public async Task<bool> RegisterAsync(string email, string password, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        // Registered users are learners by default; creator/admin privileges are never self-assigned.
        var user = new IdentityUser<Guid> { Id = Guid.NewGuid(), UserName = email, Email = email };
        return (await users.CreateAsync(user, password)).Succeeded;
    }
    public async Task<bool> LoginAsync(string email, string password, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var result = await signIn.PasswordSignInAsync(email, password, isPersistent: false, lockoutOnFailure: true);
        return result.Succeeded;
    }
    public async Task LogoutAsync(CancellationToken ct) { ct.ThrowIfCancellationRequested(); await signIn.SignOutAsync(); }
    public async Task<Actor?> GetActorAsync(Guid userId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || await users.IsLockedOutAsync(user)) return null;
        var permissions = new HashSet<string>(StringComparer.Ordinal);
        foreach (var roleName in await users.GetRolesAsync(user))
        {
            var role = await roles.FindByNameAsync(roleName);
            if (role is null) continue;
            foreach (var claim in await roles.GetClaimsAsync(role))
                if (claim.Type == "permission" && Permissions.All.Contains(claim.Value)) permissions.Add(claim.Value);
        }
        return new Actor(userId, permissions);
    }
}