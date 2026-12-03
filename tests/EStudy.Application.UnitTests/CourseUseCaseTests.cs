using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Content;

namespace EStudy.Application.UnitTests;

public sealed class CourseUseCaseTests
{
    [Fact]
    public async Task LearnerCannotCreateCourse()
    { var store = new Store(); var ex = await Assert.ThrowsAsync<UseCaseException>(() => Service(store).CreateAsync(new Actor(Guid.NewGuid(), new HashSet<string>()), "Travel", "A1", default)); Assert.Equal(403, ex.Status); Assert.Equal(0, store.Commits); }
    [Fact]
    public async Task CreatorCannotModifyAnotherCreatorsCourse()
    { var store = new Store(); var service = Service(store); var c = await service.CreateAsync(Creator(), "Travel", "A1", default); var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.AddLessonAsync(Creator(), c.Id, c.Revision, "Hello", "Say hello", default)); Assert.Equal(404, ex.Status); Assert.Equal(1, store.Commits); }
    [Fact]
    public async Task StaleRevisionDoesNotMutate()
    { var store = new Store(); var service = Service(store); var actor = Creator(); var c = await service.CreateAsync(actor, "Travel", "A1", default); var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.AddLessonAsync(actor, c.Id, Guid.NewGuid(), "Hello", "Say hello", default)); Assert.Equal(409, ex.Status); Assert.Empty(store.Course!.Lessons); }
    [Fact]
    public async Task CreateWithSummaryObjectiveAndTopics()
    {
        var store = new Store(); var service = Service(store);
        var c = await service.CreateAsync(Creator(), "Travel", "A1", default, "  Travel English  ", "Introduce yourself", ["speaking", "Travel"]);
        Assert.Equal("Travel English", c.Summary);
        Assert.Equal("Introduce yourself", c.Objective);
        Assert.Equal(["speaking", "travel"], c.Topics!.Select(t => t.Slug));
        Assert.Equal(1, store.Commits);
    }
    [Fact]
    public async Task CreateWithUnknownTopicIsRejectedWithoutCommit()
    {
        var store = new Store(); var service = Service(store);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.CreateAsync(Creator(), "Travel", "A1", default, null, null, ["cooking"]));
        Assert.Equal(400, ex.Status); Assert.Equal("content.invalid_topic", ex.Code); Assert.Equal(0, store.Commits);
    }
    [Fact]
    public async Task CreateWithMoreThanThreeTopicsIsRejectedWithoutCommit()
    {
        var store = new Store(); var service = Service(store);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.CreateAsync(Creator(), "Travel", "A1", default, null, null, ["grammar", "vocabulary", "speaking", "listening"]));
        Assert.Equal(400, ex.Status); Assert.Equal(0, store.Commits);
    }
    [Fact]
    public async Task CreateWithDuplicateTopicsIsRejectedWithoutCommit()
    {
        var store = new Store(); var service = Service(store);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.CreateAsync(Creator(), "Travel", "A1", default, null, null, ["grammar", "Grammar"]));
        Assert.Equal(400, ex.Status); Assert.Equal(0, store.Commits);
    }
    [Fact]
    public async Task CreateWithTooLongSummaryIsRejectedWithoutCommit()
    {
        var store = new Store(); var service = Service(store);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.CreateAsync(Creator(), "Travel", "A1", default, new string('x', 2001)));
        Assert.Equal(400, ex.Status); Assert.Equal(0, store.Commits);
    }
    [Fact]
    public async Task CatalogRejectsInvalidLevel()
    {
        var store = new Store();
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => Service(store).CatalogAsync("X9", null, 1, default));
        Assert.Equal(400, ex.Status);
        Assert.Equal("content.invalid_level", ex.Code);
    }
    [Fact]
    public async Task CatalogRejectsNumericLevel()
    {
        var store = new Store();
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => Service(store).CatalogAsync("0", null, 1, default));
        Assert.Equal(400, ex.Status);
        Assert.Equal("content.invalid_level", ex.Code);
    }
    [Fact]
    public async Task CatalogRejectsCombinedLevel()
    {
        var store = new Store();
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => Service(store).CatalogAsync("A1,A2", null, 1, default));
        Assert.Equal(400, ex.Status);
        Assert.Equal("content.invalid_level", ex.Code);
    }
    [Fact]
    public async Task CatalogPassesLevelAndSearchToQuery()
    {
        var store = new Store();
        var page = await Service(store).CatalogAsync("b1", "  Travel  ", 0, default);
        Assert.Equal(ProficiencyLevel.B1, store.LastFilter!.Level);
        Assert.Equal("Travel", store.LastFilter.Search);
        Assert.Equal(1, store.LastFilter.Page);
        Assert.Same(store.Page, page);
    }
    [Fact]
    public async Task CatalogRejectsOverlongSearch()
    {
        var store = new Store();
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => Service(store).CatalogAsync(null, new string('a', 161), 1, default));
        Assert.Equal(400, ex.Status);
    }
    [Fact]
    public async Task PreviewMissingCourseReturns404()
    {
        var store = new Store();
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => Service(store).PreviewAsync(Guid.NewGuid(), default));
        Assert.Equal(404, ex.Status);
        Assert.Equal("content.not_found", ex.Code);
    }
    [Fact]
    public async Task PreviewReturnsPublishedCourse()
    {
        var store = new Store();
        var id = Guid.NewGuid();
        store.Preview = new CoursePreview(id, Guid.NewGuid(), "Travel", "B1", null, [new PreviewLessonDto(Guid.NewGuid(), "Hello", 1)]);
        var preview = await Service(store).PreviewAsync(id, default);
        Assert.Equal("Travel", preview.Title);
        Assert.Single(preview.Lessons);
        Assert.Equal("Hello", preview.Lessons[0].Title);
    }
    [Fact]
    public async Task AdminWithoutApprovePermissionCannotApprove()
    { var store = new Store(); var service = Service(store); var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.ApproveAsync(new Actor(Guid.NewGuid(), new HashSet<string> { Permissions.AdminAccess, Permissions.Review }), Guid.NewGuid(), Guid.NewGuid(), default)); Assert.Equal(403, ex.Status); Assert.Equal(0, store.Commits); }
    [Fact]
    public async Task AddLessonWithoutSectionGoesToDefaultSection()
    {
        var store = new Store(); var service = Service(store); var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var updated = await service.AddLessonAsync(actor, c.Id, c.Revision, "Hello", "Say hello", default);
        Assert.Single(updated.Sections!); Assert.True(updated.Sections![0].IsDefault); Assert.Equal("Bài học", updated.Sections![0].Title);
        Assert.Single(updated.Sections![0].Lessons); Assert.Equal(updated.Sections![0].Id, updated.Lessons[0].SectionId);
        Assert.Equal(2, store.Commits);
    }
    [Fact]
    public async Task AddSectionAndRenameSection()
    {
        var store = new Store(); var service = Service(store); var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var withSection = await service.AddSectionAsync(actor, c.Id, c.Revision, "Basics", "Start here", default);
        Assert.Single(withSection.Sections!); Assert.Equal("Basics", withSection.Sections![0].Title); Assert.Equal("Start here", withSection.Sections![0].Objective);
        var renamed = await service.RenameSectionAsync(actor, c.Id, withSection.Sections![0].Id, withSection.Revision, "Getting started", null, default);
        Assert.Equal("Getting started", renamed.Sections![0].Title); Assert.Null(renamed.Sections![0].Objective);
        Assert.Equal(3, store.Commits);
    }
    [Fact]
    public async Task ReorderSectionsWithWrongListIsRejectedWithoutCommit()
    {
        var store = new Store(); var service = Service(store); var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var first = await service.AddSectionAsync(actor, c.Id, c.Revision, "One", null, default);
        var second = await service.AddSectionAsync(actor, first.Id, first.Revision, "Two", null, default);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.ReorderSectionsAsync(actor, c.Id, second.Revision, [second.Sections![0].Id], default));
        Assert.Equal(400, ex.Status); Assert.Equal("content.invalid_order", ex.Code); Assert.Equal(3, store.Commits);
        Assert.Equal(["One", "Two"], store.Course!.Sections.Select(s => s.Title));
    }
    [Fact]
    public async Task MoveLessonAcrossSections()
    {
        var store = new Store(); var service = Service(store); var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var withLesson = await service.AddLessonAsync(actor, c.Id, c.Revision, "Hello", "Say hello", default);
        var sectionId = withLesson.Sections![0].Id;
        var withSection = await service.AddSectionAsync(actor, c.Id, withLesson.Revision, "Basics", null, default);
        var targetId = withSection.Sections!.First(s => s.Title == "Basics").Id;
        var withSecond = await service.AddLessonAsync(actor, c.Id, withSection.Revision, "Bye", "Say bye", default, sectionId: targetId);
        var moved = await service.MoveLessonAsync(actor, c.Id, withSecond.Lessons.First(l => l.Title == "Bye").Id, withSecond.Revision, sectionId, 1, default);
        Assert.Equal(["Bye", "Hello"], moved.Sections!.First(s => s.Id == sectionId).Lessons.Select(l => l.Title));
        Assert.Empty(moved.Sections!.First(s => s.Id == targetId).Lessons);
    }
    [Fact]
    public async Task EditLessonOnMissingLessonReturns404()
    {
        var store = new Store(); var service = Service(store); var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.EditLessonAsync(actor, c.Id, Guid.NewGuid(), c.Revision, "X", "Y", default));
        Assert.Equal(404, ex.Status); Assert.Equal("content.not_found", ex.Code); Assert.Equal(1, store.Commits);
    }
    [Fact]
    public async Task AddLessonIntoMissingSectionReturns404()
    {
        var store = new Store(); var service = Service(store); var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.AddLessonAsync(actor, c.Id, c.Revision, "Hello", "Say hello", default, sectionId: Guid.NewGuid()));
        Assert.Equal(404, ex.Status); Assert.Equal("content.not_found", ex.Code); Assert.Equal(1, store.Commits);
    }
    [Fact]
    public async Task AddExerciseCreatesBlock()
    {
        var store = new Store(); var service = Service(store); var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var withLesson = await service.AddLessonAsync(actor, c.Id, c.Revision, "Hello", "Say hello", default);
        var lessonId = withLesson.Lessons[0].Id;
        var prompt = """{"prompt":"What is 2 + 2?","options":[{"id":"a","text":"3"},{"id":"b","text":"4"}]}""";
        var result = await service.AddExerciseAsync(actor, c.Id, lessonId, withLesson.Revision, "mcq", prompt, """{"correctOptionIds":["b"]}""", "Well done.", 5, true, default);
        var blocks = result.Lessons[0].Blocks;
        Assert.Equal(2, blocks.Count);
        Assert.Equal("Instruction", blocks[0].Type); Assert.Equal("Say hello", blocks[0].Payload.GetProperty("text").GetString());
        Assert.Equal("Exercise", blocks[1].Type); Assert.Equal("mcq/1", blocks[1].SchemaVersion);
        Assert.Equal("mcq", blocks[1].Exercise!.Type); Assert.Equal("b", blocks[1].Exercise!.Answer.GetProperty("correctOptionIds")[0].GetString());
        Assert.Equal("Well done.", blocks[1].Exercise!.Feedback); Assert.True(blocks[1].Exercise!.Required); Assert.Equal(5, blocks[1].Exercise!.MaxPoints);
        Assert.Equal(3, store.Commits);
    }
    [Fact]
    public async Task AddExerciseDefaultsPointsAndRequired()
    {
        var store = new Store(); var service = Service(store); var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var withLesson = await service.AddLessonAsync(actor, c.Id, c.Revision, "Hello", "Say hello", default);
        var result = await service.AddExerciseAsync(actor, c.Id, withLesson.Lessons[0].Id, withLesson.Revision, "typing", """{"prompt":"Say hello."}""", """{"expected":"Xin chào"}""", null, null, null, default);
        Assert.Equal(1, result.Lessons[0].Blocks[1].Exercise!.MaxPoints);
        Assert.True(result.Lessons[0].Blocks[1].Exercise!.Required);
    }
    [Fact]
    public async Task AddExerciseWithInvalidSchemaIsRejectedWithoutCommit()
    {
        var store = new Store(); var service = Service(store); var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var withLesson = await service.AddLessonAsync(actor, c.Id, c.Revision, "Hello", "Say hello", default);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.AddExerciseAsync(actor, c.Id, withLesson.Lessons[0].Id, withLesson.Revision, "mcq",
            """{"prompt":"Pick one.","options":[{"id":"a","text":"Only"}]}""", """{"correctOptionIds":["a"]}""", null, null, null, default));
        Assert.Equal(400, ex.Status); Assert.Equal("content.invalid_exercise", ex.Code); Assert.Equal(2, store.Commits);
        Assert.Single(store.Course!.Lessons[0].Blocks);
    }
    [Fact]
    public async Task AddExerciseWithUnknownTypeIsRejected()
    {
        var store = new Store(); var service = Service(store); var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var withLesson = await service.AddLessonAsync(actor, c.Id, c.Revision, "Hello", "Say hello", default);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.AddExerciseAsync(actor, c.Id, withLesson.Lessons[0].Id, withLesson.Revision, "ordering",
            """{"prompt":"Order them.","items":["a","b"]}""", """{"order":["a","b"]}""", null, null, null, default));
        Assert.Equal(400, ex.Status); Assert.Equal("content.invalid_exercise", ex.Code); Assert.Equal(2, store.Commits);
    }
    [Fact]
    public async Task AddExerciseToMissingLessonReturns404()
    {
        var store = new Store(); var service = Service(store); var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.AddExerciseAsync(actor, c.Id, Guid.NewGuid(), c.Revision, "mcq",
            """{"prompt":"Q?","options":[{"id":"a","text":"1"},{"id":"b","text":"2"}]}""", """{"correctOptionIds":["a"]}""", null, null, null, default));
        Assert.Equal(404, ex.Status); Assert.Equal("content.not_found", ex.Code); Assert.Equal(1, store.Commits);
    }
    [Fact]
    public async Task AddInstructionBlockAppends()
    {
        var store = new Store(); var service = Service(store); var actor = Creator();
        var c = await service.CreateAsync(actor, "Travel", "A1", default);
        var withLesson = await service.AddLessonAsync(actor, c.Id, c.Revision, "Hello", "Say hello", default);
        var result = await service.AddInstructionBlockAsync(actor, c.Id, withLesson.Lessons[0].Id, withLesson.Revision, "Read again.", default);
        Assert.Equal(2, result.Lessons[0].Blocks.Count);
        Assert.Equal("Read again.", result.Lessons[0].Blocks[1].Payload.GetProperty("text").GetString());
        Assert.Equal(3, store.Commits);
    }
    [Theory]
    [InlineData("approve", Permissions.Review)]
    [InlineData("return", Permissions.Approve)]
    [InlineData("publish", Permissions.Approve)]
    public async Task ReviewActionsRequireTheirOwnGrant(string action, string otherGrant)
    {
        var store = new Store();
        var actor = new Actor(Guid.NewGuid(), new HashSet<string> { Permissions.AdminAccess, otherGrant });
        var service = Service(store);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => action switch
        {
            "approve" => service.ApproveAsync(actor, Guid.NewGuid(), Guid.NewGuid(), default),
            "return" => service.ReturnAsync(actor, Guid.NewGuid(), Guid.NewGuid(), "reason", default),
            _ => service.PublishAsync(actor, Guid.NewGuid(), Guid.NewGuid(), default)
        });
        Assert.Equal(403, ex.Status);
        Assert.Equal(0, store.Commits);
    }

    [Fact]
    public async Task ReviewReturnResubmitAndApprovalRequireFreshRevisionAndIndependentReviewer()
    {
        var store = new Store();
        var service = Service(store);
        var author = new Actor(Guid.NewGuid(), new HashSet<string> { Permissions.Create, Permissions.AdminAccess, Permissions.Approve, Permissions.Review, Permissions.Publish });
        var admin = new Actor(Guid.NewGuid(), new HashSet<string> { Permissions.AdminAccess, Permissions.Approve, Permissions.Review });
        var c = await service.CreateAsync(author, "Travel", "A1", default);
        c = await service.AddLessonAsync(author, c.Id, c.Revision, "Hello", "Say hello", default);
        c = await service.SubmitAsync(author, c.Id, c.Revision, default);
        var submitted = c;
        Assert.Equal(author.Id, c.AuthorId);
        Assert.Equal("content.self_review", (await Assert.ThrowsAsync<UseCaseException>(() => service.ApproveAsync(author, c.Id, c.Revision, default))).Code);
        Assert.Equal("content.self_review", (await Assert.ThrowsAsync<UseCaseException>(() => service.ReturnAsync(author, c.Id, c.Revision, "Self", default))).Code);
        Assert.Equal("content.invalid_text", (await Assert.ThrowsAsync<UseCaseException>(() => service.ReturnAsync(admin, c.Id, c.Revision, " ", default))).Code);
        Assert.Equal("content.invalid_transition", (await Assert.ThrowsAsync<UseCaseException>(() => service.PublishAsync(author, c.Id, c.Revision, default))).Code);
        Assert.Equal(3, store.Commits);
        Assert.Equal(submitted.Revision, store.Course!.Revision);
        c = await service.ReturnAsync(admin, c.Id, c.Revision, "  Correct this  ", default);
        Assert.Equal("Correct this", c.ReviewNote);
        Assert.Equal("ChangesRequested", c.Status);
        c = await service.SubmitAsync(author, c.Id, c.Revision, default);
        Assert.Null(c.ReviewNote);
        Assert.Null(store.Course!.ReviewerId);
        Assert.Equal("content.stale_revision", (await Assert.ThrowsAsync<UseCaseException>(() => service.ApproveAsync(admin, c.Id, submitted.Revision, default))).Code);
        var approved = await service.ApproveAsync(admin, c.Id, c.Revision, default);
        Assert.True(store.Course!.HasIndependentApproval());
        Assert.Equal("content.stale_revision", (await Assert.ThrowsAsync<UseCaseException>(() => service.ApproveAsync(admin, c.Id, c.Revision, default))).Code);
        Assert.Equal("content.invalid_transition", (await Assert.ThrowsAsync<UseCaseException>(() => service.ReturnAsync(admin, approved.Id, approved.Revision, "late", default))).Code);
        // Existing M0 contract: the independently approved author can publish
        // with a separate grant. Do not silently change this pending policy.
        var published = await service.PublishAsync(author, approved.Id, approved.Revision, default);
        Assert.Equal("Published", published.Status);
        Assert.Equal(admin.Id, store.Course!.ReviewerId);
        Assert.Equal(7, store.Commits);
    }

    private static Actor Creator() => new(Guid.NewGuid(), new HashSet<string> { Permissions.Create });
    private static CourseUseCases Service(Store store) => new(store, store, store, TimeProvider.System);
    private sealed class Store : ICourseRepository, ICourseQueries, IUnitOfWork
    {
        public CourseVersion? Course { get; private set; }
        public int Commits { get; private set; }
        public CatalogFilter? LastFilter { get; private set; }
        public CatalogPage Page { get; } = new([], 0, 1, 30, 0);
        public CoursePreview? Preview { get; set; }
        public void Add(CourseVersion version) => Course = version;
        public Task<CourseVersion?> FindAsync(Guid id, CancellationToken ct) => Task.FromResult(Course?.Id == id ? Course : null);
        public Task CommitAsync(CancellationToken ct) { Commits++; return Task.CompletedTask; }
        public Task CommitReorderAsync(Guid courseId, CancellationToken ct) { Commits++; return Task.CompletedTask; }
        public Task<CatalogPage> CatalogAsync(CatalogFilter filter, CancellationToken ct) { LastFilter = filter; return Task.FromResult(Page); }
        public Task<CoursePreview?> PreviewAsync(Guid id, CancellationToken ct) => Task.FromResult(Preview?.Id == id ? Preview : null);
        public Task<IReadOnlyList<CourseDto>> OwnAsync(Guid authorId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<CourseDto>> PendingAsync(CancellationToken ct) => throw new NotSupportedException();
    }
}
