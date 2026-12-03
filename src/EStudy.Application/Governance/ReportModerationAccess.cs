using EStudy.Application.Common;
using EStudy.Application.Identity;

namespace EStudy.Application.Governance;

// Scope must be resolved from trusted persistence, not caller-supplied flags.
// No default implementation: lack of an approved scope model blocks wiring.
public interface IReportModerationScope
{
    Task<bool> CanModerateAsync(Guid actorId, Guid reportId, CancellationToken ct);
}

public sealed class ReportModerationAccess(IIdentityAccess identity, IReportModerationScope scope)
{
    // Feature-local until the permission catalogue is coordinated with UC-28.
    // Do not add default grants or change the current Identity whitelist here.
    public const string ResolvePermission = "reports.resolve";

    public static void RequireGrants(Actor? actor)
    {
        if (actor is null || actor.Id == Guid.Empty)
            throw new UseCaseException(401, "auth.unauthenticated", "Authentication required.");
        if (!actor.Has(Permissions.AdminAccess) || !actor.Has(ResolvePermission))
            throw new UseCaseException(403, "reports.forbidden", "Report moderation is not permitted.");
    }

    public async Task RequireResourceAsync(Actor? actor, Guid reportId, CancellationToken ct)
    {
        RequireGrants(actor);
        if (reportId == Guid.Empty || !await scope.CanModerateAsync(actor!.Id, reportId, ct))
            throw new UseCaseException(404, "reports.not_found", "Report not found.");
    }

    public async Task RequireEligibleAssigneeAsync(Actor? actor, Guid reportId, Guid assigneeId, CancellationToken ct)
    {
        // Never resolve a candidate before authorizing the requesting moderator.
        await RequireResourceAsync(actor, reportId, ct);
        if (assigneeId == Guid.Empty)
            throw Ineligible();
        var assignee = await identity.GetActorAsync(assigneeId, ct);
        if (assignee is null || assignee.Id != assigneeId ||
            !assignee.Has(Permissions.AdminAccess) || !assignee.Has(ResolvePermission) ||
            !await scope.CanModerateAsync(assigneeId, reportId, ct))
            throw Ineligible();
    }

    private static UseCaseException Ineligible() =>
        new(400, "reports.ineligible_assignee", "Assignee is not eligible for this report.");
}

public sealed class ReportQueueWindow
{
    private ReportQueueWindow(int page, int pageSize)
    {
        Page = page;
        PageSize = pageSize;
    }

    public int Page { get; }
    public int PageSize { get; }
    public int Offset => (Page - 1) * PageSize;

    public static ReportQueueWindow Create(int page, int pageSize)
    {
        if (page is < 1 or > 1000 || pageSize is < 1 or > 100)
            throw new UseCaseException(400, "reports.invalid_page", "Page must be 1–1000 and page size 1–100.");
        return new ReportQueueWindow(page, pageSize);
    }
}
