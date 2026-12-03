using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Governance;

namespace EStudy.Application.Governance;

// Internal projections, not the HTTP or shared database contract. Intentionally
// no reporter identity, raw reason, outcome text or account profile fields.
public enum ModerationTargetKind { Course, User }
public sealed record ReportQueueItem(Guid Id, ModerationTargetKind TargetKind, Guid TargetId,
    ModerationStage Stage, Guid Revision, DateTimeOffset CreatedAt);
public sealed record ReportModerationDetail(ReportQueueItem Report, Guid? AssignedAdminId, DateTimeOffset? ResolvedAt);
public sealed record ReportQueueSlice(IReadOnlyList<ReportQueueItem> Items, int Total);
public sealed record ReportQueuePage(IReadOnlyList<ReportQueueItem> Items, int Total, int Page, int PageSize)
{
    public int TotalPages => Total / PageSize + (Total % PageSize == 0 ? 0 : 1);
}

// Adapter must apply current trusted resource scope before filter/count/offset,
// then order by CreatedAt and Id. Detail must use the same scoped predicate.
// Never fetch an unscoped result and filter after paging in the application.
public interface IReportModerationReadStore
{
    Task<ReportQueueSlice> ListScopedAsync(Guid actorId, ReportQueueWindow window, ModerationStage? stage, CancellationToken ct);
    Task<ReportModerationDetail?> FindScopedAsync(Guid actorId, Guid reportId, CancellationToken ct);
}

public sealed class ReportModerationQueries(ReportModerationAccess access, IReportModerationReadStore store)
{
    public async Task<ReportQueuePage> ListAsync(Actor? actor, int page, int pageSize, ModerationStage? stage, CancellationToken ct)
    {
        ReportModerationAccess.RequireGrants(actor);
        var window = ReportQueueWindow.Create(page, pageSize);
        if (stage is not null && !Enum.IsDefined(stage.Value))
            throw new UseCaseException(400, "reports.invalid_stage", "Invalid report stage.");

        var slice = await store.ListScopedAsync(actor!.Id, window, stage, ct);
        return new ReportQueuePage(slice.Items, slice.Total, window.Page, window.PageSize);
    }

    public async Task<ReportModerationDetail> DetailAsync(Actor? actor, Guid reportId, CancellationToken ct)
    {
        await access.RequireResourceAsync(actor, reportId, ct);
        // Reapply the scope in the projection query. A permission/scope change
        // between the guard and the read must not expose a previously visible row.
        return await store.FindScopedAsync(actor!.Id, reportId, ct)
            ?? throw new UseCaseException(404, "reports.not_found", "Report not found.");
    }
}
