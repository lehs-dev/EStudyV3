using EStudy.Application.Common;
using EStudy.Application.Governance;
using EStudy.Application.Identity;

namespace EStudy.Application.UnitTests;

public sealed class ReportModerationAccessTests
{
    [Fact]
    public async Task AnonymousCannotProbeScope()
    {
        var fixture = new Fixture();
        var error = await Assert.ThrowsAsync<UseCaseException>(() => fixture.Access.RequireResourceAsync(null, fixture.Report, default));
        Assert.Equal(401, error.Status);
        Assert.Equal(0, fixture.ScopeCalls);
    }

    [Theory]
    [InlineData(Permissions.AdminAccess)]
    [InlineData(ReportModerationAccess.ResolvePermission)]
    public async Task EachGrantAloneIsInsufficient(string grant)
    {
        var fixture = new Fixture();
        var actor = new Actor(Guid.NewGuid(), new HashSet<string> { grant });
        var error = await Assert.ThrowsAsync<UseCaseException>(() => fixture.Access.RequireResourceAsync(actor, fixture.Report, default));
        Assert.Equal(403, error.Status);
        Assert.Equal(0, fixture.ScopeCalls);
    }

    [Fact]
    public async Task ForeignAndUnknownReportAreIndistinguishableAndDoNotProbeAssignee()
    {
        var fixture = new Fixture();
        var actor = Moderator();
        var error = await Assert.ThrowsAsync<UseCaseException>(() =>
            fixture.Access.RequireEligibleAssigneeAsync(actor, fixture.Report, Guid.NewGuid(), default));
        Assert.Equal(404, error.Status);
        Assert.Equal("reports.not_found", error.Code);
        Assert.Equal(0, fixture.IdentityCalls);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(Permissions.AdminAccess, true)]
    [InlineData(ReportModerationAccess.ResolvePermission, true)]
    [InlineData("both", false)]
    public async Task AssigneeNeedsCurrentActorBothGrantsAndScope(string? grant, bool candidateInScope)
    {
        var fixture = new Fixture();
        var actor = Moderator();
        fixture.Allowed.Add(actor.Id);
        var candidate = Guid.NewGuid();
        if (grant is not null)
            fixture.Candidate = grant == "both" ? Moderator(candidate) : new Actor(candidate, new HashSet<string> { grant });
        if (candidateInScope) fixture.Allowed.Add(candidate);
        var error = await Assert.ThrowsAsync<UseCaseException>(() =>
            fixture.Access.RequireEligibleAssigneeAsync(actor, fixture.Report, candidate, default));
        Assert.Equal("reports.ineligible_assignee", error.Code);
        Assert.Equal(1, fixture.IdentityCalls);
    }

    [Fact]
    public async Task ScopedModeratorCanAssignScopedEligibleAdmin()
    {
        var fixture = new Fixture();
        var actor = Moderator();
        fixture.Candidate = Moderator();
        fixture.Allowed.UnionWith([actor.Id, fixture.Candidate.Id]);
        await fixture.Access.RequireEligibleAssigneeAsync(actor, fixture.Report, fixture.Candidate.Id, default);
        Assert.Equal(2, fixture.ScopeCalls);
        Assert.Equal(1, fixture.IdentityCalls);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1001, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public void PaginationRejectsUnboundedRequests(int page, int size)
    {
        Assert.Equal(400, Assert.Throws<UseCaseException>(() => ReportQueueWindow.Create(page, size)).Status);
    }

    [Fact]
    public void PaginationCalculatesBoundedOffset()
    {
        var window = ReportQueueWindow.Create(1000, 100);
        Assert.Equal(99900, window.Offset);
    }

    private static Actor Moderator(Guid? id = null) =>
        new(id ?? Guid.NewGuid(), new HashSet<string> { Permissions.AdminAccess, ReportModerationAccess.ResolvePermission });

    private sealed class Fixture : IIdentityAccess, IReportModerationScope
    {
        public Guid Report { get; } = Guid.NewGuid();
        public HashSet<Guid> Allowed { get; } = [];
        public Actor? Candidate { get; set; }
        public int ScopeCalls { get; private set; }
        public int IdentityCalls { get; private set; }
        public ReportModerationAccess Access => new(this, this);

        public Task<bool> CanModerateAsync(Guid actorId, Guid reportId, CancellationToken ct)
        {
            ScopeCalls++;
            return Task.FromResult(reportId == Report && Allowed.Contains(actorId));
        }

        public Task<Actor?> GetActorAsync(Guid userId, CancellationToken ct)
        {
            IdentityCalls++;
            return Task.FromResult(Candidate?.Id == userId ? Candidate : null);
        }

        public Task<bool> LoginAsync(string email, string password, bool rememberMe, CancellationToken ct) => throw new NotSupportedException();
        public Task LogoutAsync(CancellationToken ct) => throw new NotSupportedException();
    }
}
