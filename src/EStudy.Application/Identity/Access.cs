namespace EStudy.Application.Identity;

public static class Permissions
{
    public const string AdminAccess = "admin.access";
    public const string Create = "content.create";
    public const string Review = "content.review";
    public const string Approve = "content.approve";
    public const string Publish = "content.publish";
    public const string ManageRoles = "roles.manage";
    public const string AssignRoles = "roles.assign";
    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly(new[] { AdminAccess, Create, Review, Approve, Publish, ManageRoles, AssignRoles });
}
public sealed record Actor(Guid Id, IReadOnlySet<string> Permissions)
{
    public bool Has(string permission) => Permissions.Contains(permission);
}
public interface IIdentityAccess
{
    Task<bool> RegisterAsync(string email, string password, CancellationToken ct);
    Task<bool> LoginAsync(string email, string password, CancellationToken ct);
    Task LogoutAsync(CancellationToken ct);
    Task<Actor?> GetActorAsync(Guid userId, CancellationToken ct);
}
