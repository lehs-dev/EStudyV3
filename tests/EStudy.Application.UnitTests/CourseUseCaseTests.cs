using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Content;

namespace EStudy.Application.UnitTests;
public sealed class CourseUseCaseTests
{
    [Fact] public async Task LearnerCannotCreateCourse()
    { var store = new Store(); var ex = await Assert.ThrowsAsync<UseCaseException>(() => Service(store).CreateAsync(new Actor(Guid.NewGuid(), new HashSet<string>()), "Travel", "A1", default)); Assert.Equal(403, ex.Status); Assert.Equal(0, store.Commits); }
    [Fact] public async Task CreatorCannotModifyAnotherCreatorsCourse()
    { var store = new Store(); var service = Service(store); var c = await service.CreateAsync(Creator(), "Travel", "A1", default); var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.AddLessonAsync(Creator(), c.Id, c.Revision, "Hello", "Say hello", default)); Assert.Equal(404, ex.Status); Assert.Equal(1, store.Commits); }
    [Fact] public async Task StaleRevisionDoesNotMutate()
    { var store = new Store(); var service = Service(store); var actor = Creator(); var c = await service.CreateAsync(actor, "Travel", "A1", default); var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.AddLessonAsync(actor, c.Id, Guid.NewGuid(), "Hello", "Say hello", default)); Assert.Equal(409, ex.Status); Assert.Empty(store.Course!.Lessons); }
    [Fact] public async Task CreateWithSummaryObjectiveAndTopics()
    {
        var store = new Store(); var service = Service(store);
        var c = await service.CreateAsync(Creator(), "Travel", "A1", default, "  Travel English  ", "Introduce yourself", ["speaking", "Travel"]);
        Assert.Equal("Travel English", c.Summary);
        Assert.Equal("Introduce yourself", c.Objective);
        Assert.Equal(["speaking", "travel"], c.Topics!.Select(t => t.Slug));
        Assert.Equal(1, store.Commits);
    }
    [Fact] public async Task CreateWithUnknownTopicIsRejectedWithoutCommit()
    {
        var store = new Store(); var service = Service(store);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.CreateAsync(Creator(), "Travel", "A1", default, null, null, ["cooking"]));
        Assert.Equal(400, ex.Status); Assert.Equal("content.invalid_topic", ex.Code); Assert.Equal(0, store.Commits);
    }
    [Fact] public async Task CreateWithMoreThanThreeTopicsIsRejectedWithoutCommit()
    {
        var store = new Store(); var service = Service(store);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.CreateAsync(Creator(), "Travel", "A1", default, null, null, ["grammar", "vocabulary", "speaking", "listening"]));
        Assert.Equal(400, ex.Status); Assert.Equal(0, store.Commits);
    }
    [Fact] public async Task CreateWithDuplicateTopicsIsRejectedWithoutCommit()
    {
        var store = new Store(); var service = Service(store);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.CreateAsync(Creator(), "Travel", "A1", default, null, null, ["grammar", "Grammar"]));
        Assert.Equal(400, ex.Status); Assert.Equal(0, store.Commits);
    }
    [Fact] public async Task CreateWithTooLongSummaryIsRejectedWithoutCommit()
    {
        var store = new Store(); var service = Service(store);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.CreateAsync(Creator(), "Travel", "A1", default, new string('x', 2001)));
        Assert.Equal(400, ex.Status); Assert.Equal(0, store.Commits);
    }
    [Fact] public async Task AdminWithoutApprovePermissionCannotApprove()
    { var store = new Store(); var service = Service(store); var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.ApproveAsync(new Actor(Guid.NewGuid(), new HashSet<string> { Permissions.AdminAccess, Permissions.Review }), Guid.NewGuid(), Guid.NewGuid(), default)); Assert.Equal(403, ex.Status); Assert.Equal(0, store.Commits); }
    private static Actor Creator() => new(Guid.NewGuid(), new HashSet<string> { Permissions.Create });
    private static CourseUseCases Service(Store store) => new(store, store, store, TimeProvider.System);
    private sealed class Store : ICourseRepository, ICourseQueries, IUnitOfWork
    {
        public CourseVersion? Course { get; private set; }
        public int Commits { get; private set; }
        public void Add(CourseVersion version) => Course = version;
        public Task<CourseVersion?> FindAsync(Guid id, CancellationToken ct) => Task.FromResult(Course?.Id == id ? Course : null);
        public Task CommitAsync(CancellationToken ct) { Commits++; return Task.CompletedTask; }
        public Task<IReadOnlyList<CatalogItem>> CatalogAsync(int page, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<CourseDto>> OwnAsync(Guid authorId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<CourseDto>> PendingAsync(CancellationToken ct) => throw new NotSupportedException();
    }
}