using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Governance;
using EStudy.Application.Identity;
using EStudy.Domain.Governance;

namespace EStudy.Application.UnitTests;

public sealed class ReportModerationQueryTests
{
    [Fact]
    public async Task QueueUsesTrustedActorAndValidatedWindow()
    {
        var fixture = new Fixture();
        var page = await fixture.Queries.ListAsync(fixture.Admin, 2, 10, ModerationStage.Assigned, default);
        Assert.Equal(fixture.Admin.Id, fixture.ReadActor);
        Assert.Equal(10, fixture.ReadWindow!.Offset);
        Assert.Equal(ModerationStage.Assigned, fixture.ReadStage);
        Assert.Equal(21, page.Total);
        Assert.Equal(3, page.TotalPages);
        Assert.Equal(2, page.Page);
    }

    [Fact]
    public async Task InvalidPageStageAndMissingGrantNeverQueryStore()
    {
        var fixture = new Fixture();
        var insufficient = new Actor(Guid.NewGuid(), new HashSet<string> { Permissions.AdminAccess });
        Assert.Equal(403, (await Assert.ThrowsAsync<UseCaseException>(() =>
            fixture.Queries.ListAsync(insufficient, 1, 20, null, default))).Status);
        Assert.Equal(400, (await Assert.ThrowsAsync<UseCaseException>(() =>
            fixture.Queries.ListAsync(fixture.Admin, 0, 20, null, default))).Status);
        Assert.Equal(400, (await Assert.ThrowsAsync<UseCaseException>(() =>
            fixture.Queries.ListAsync(fixture.Admin, 1, 20, (ModerationStage)999, default))).Status);
        Assert.Equal(0, fixture.ReadCalls);
    }

    [Fact]
    public async Task DetailDoesNotReadOutsideScopeAndRechecksScopeInPort()
    {
        var fixture = new Fixture();
        var error = await Assert.ThrowsAsync<UseCaseException>(() =>
            fixture.Queries.DetailAsync(fixture.Admin, fixture.Item.Id, default));
        Assert.Equal(404, error.Status);
        Assert.Equal(0, fixture.ReadCalls);

        fixture.ScopeAllowed = true;
        // Model a scoped query miss after the authorization guard.
        error = await Assert.ThrowsAsync<UseCaseException>(() =>
            fixture.Queries.DetailAsync(fixture.Admin, fixture.Item.Id, default));
        Assert.Equal(404, error.Status);
        Assert.Equal(fixture.Admin.Id, fixture.ReadActor);
        Assert.Equal(1, fixture.ReadCalls);
    }

    [Fact]
    public async Task ProjectionsDoNotCarryReporterIdentityOrFreeText()
    {
        var fixture = new Fixture { ScopeAllowed = true, ReturnDetail = true };
        var page = await fixture.Queries.ListAsync(fixture.Admin, 1, 20, null, default);
        var detail = await fixture.Queries.DetailAsync(fixture.Admin, fixture.Item.Id, default);
        Assert.Equal(fixture.Item.Id, detail.Report.Id);
        foreach (var result in new[] { JsonSerializer.Serialize(page), JsonSerializer.Serialize(detail) })
        {
            foreach (var forbidden in new[] { "reporter", "email", "name", "reason", "outcome" })
                Assert.False(result.Contains(forbidden, StringComparison.OrdinalIgnoreCase));
        }
    }

    private sealed class Fixture : IReportModerationReadStore, IReportModerationScope, IIdentityAccess
    {
        public Actor Admin { get; } = new(Guid.NewGuid(),
            new HashSet<string> { Permissions.AdminAccess, ReportModerationAccess.ResolvePermission });
        public ReportQueueItem Item { get; } = new(Guid.NewGuid(), ModerationTargetKind.Course,
            Guid.NewGuid(), ModerationStage.Assigned, Guid.NewGuid(), DateTimeOffset.UnixEpoch);
        public bool ScopeAllowed { get; set; }
        public bool ReturnDetail { get; set; }
        public int ReadCalls { get; private set; }
        public Guid ReadActor { get; private set; }
        public ReportQueueWindow? ReadWindow { get; private set; }
        public ModerationStage? ReadStage { get; private set; }
        public ReportModerationQueries Queries => new(new ReportModerationAccess(this, this), this);

        public Task<ReportQueueSlice> ListScopedAsync(Guid actorId, ReportQueueWindow window, ModerationStage? stage, CancellationToken ct)
        {
            ReadCalls++;
            ReadActor = actorId;
            ReadWindow = window;
            ReadStage = stage;
            return Task.FromResult(new ReportQueueSlice([Item], 21));
        }

        public Task<ReportModerationDetail?> FindScopedAsync(Guid actorId, Guid reportId, CancellationToken ct)
        {
            ReadCalls++;
            ReadActor = actorId;
            return Task.FromResult<ReportModerationDetail?>(ReturnDetail ? new(Item, Admin.Id, null) : null);
        }

        public Task<bool> CanModerateAsync(Guid actorId, Guid reportId, CancellationToken ct) =>
            Task.FromResult(ScopeAllowed && actorId == Admin.Id && reportId == Item.Id);

        public Task<Actor?> GetActorAsync(Guid userId, CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> LoginAsync(string email, string password, bool rememberMe, CancellationToken ct) => throw new NotSupportedException();
        public Task LogoutAsync(CancellationToken ct) => throw new NotSupportedException();
    }
}
