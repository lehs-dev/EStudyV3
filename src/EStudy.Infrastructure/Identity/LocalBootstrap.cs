using System.Security.Claims;
using EStudy.Application.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Identity;

// Explicit, local-only command. Existing registered accounts only; never run on a shared DB.
public static class LocalBootstrap
{
    public static async Task RunAsync(IServiceProvider services, string creatorEmail, string adminEmail)
    {
        if (string.Equals(creatorEmail, adminEmail, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Use two different accounts.");
        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser<Guid>>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var creator = await users.FindByEmailAsync(creatorEmail) ?? throw new InvalidOperationException("Register the creator account first.");
        var admin = await users.FindByEmailAsync(adminEmail) ?? throw new InvalidOperationException("Register the admin account first.");
        await EnsureRole("Creator", [Permissions.Create]);
        await EnsureRole("ContentAdmin", [Permissions.AdminAccess, Permissions.Review, Permissions.Approve, Permissions.Publish]);
        if (!await users.IsInRoleAsync(creator, "Creator")) Check(await users.AddToRoleAsync(creator, "Creator"));
        if (!await users.IsInRoleAsync(admin, "ContentAdmin")) Check(await users.AddToRoleAsync(admin, "ContentAdmin"));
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