using EStudy.Domain.Common;
using EStudy.Domain.Content;

namespace EStudy.Domain.UnitTests;

public sealed class CourseCloneTests
{
    [Fact]
    public void ClonePreservesOrderedSnapshotWithFreshPhysicalIdsAndRequiresReview()
    {
        var source = Published();
        var map = Map(source);
        var revision = Guid.NewGuid();

        var draft = source.CloneAsDraft(2, revision, map);

        Assert.Equal(map[source.Id], draft.Id);
        Assert.Equal(source.CourseId, draft.CourseId);
        Assert.Equal(source.AuthorId, draft.AuthorId);
        Assert.Equal(2, draft.Number);
        Assert.Equal(revision, draft.Revision);
        Assert.Equal(PublicationStatus.Draft, draft.Status);
        Assert.Null(draft.ReviewerId);
        Assert.Null(draft.ReviewNote);
        Assert.Null(draft.PublishedAt);
        Assert.Equal(source.Title, draft.Title);
        Assert.Equal(source.Level, draft.Level);
        Assert.Equal(source.Summary, draft.Summary);
        Assert.Equal(source.Objective, draft.Objective);
        Assert.Equal(source.Topics.Select(t => t.Id), draft.Topics.Select(t => t.Id));

        var expectedSections = source.Sections.OrderBy(s => s.Position).ToArray();
        Assert.Equal(expectedSections.Select(s => map[s.Id]), draft.Sections.Select(s => s.Id));
        for (var i = 0; i < expectedSections.Length; i++)
        {
            var original = expectedSections[i];
            var copy = draft.Sections[i];
            Assert.NotSame(original, copy);
            Assert.Equal((original.Title, original.Objective, original.Position, original.IsDefault),
                (copy.Title, copy.Objective, copy.Position, copy.IsDefault));
            var expectedLessons = original.Lessons.OrderBy(l => l.Position).ToArray();
            Assert.Equal(expectedLessons.Select(l => map[l.Id]), copy.Lessons.Select(l => l.Id));
            for (var j = 0; j < expectedLessons.Length; j++)
            {
                var lesson = expectedLessons[j];
                var clonedLesson = copy.Lessons[j];
                Assert.NotSame(lesson, clonedLesson);
                Assert.Equal(copy.Id, clonedLesson.SectionId);
                Assert.Same(clonedLesson, draft.Lessons.Single(l => l.Id == clonedLesson.Id));
                Assert.Equal((lesson.Title, lesson.Position, lesson.InstructionText),
                    (clonedLesson.Title, clonedLesson.Position, clonedLesson.InstructionText));
                var blocks = lesson.Blocks.OrderBy(b => b.Position).ToArray();
                Assert.Equal(blocks.Select(b => map[b.Id]), clonedLesson.Blocks.Select(b => b.Id));
                for (var k = 0; k < blocks.Length; k++)
                {
                    var block = blocks[k];
                    var clonedBlock = clonedLesson.Blocks[k];
                    Assert.NotSame(block, clonedBlock);
                    Assert.Equal(clonedLesson.Id, clonedBlock.LessonId);
                    Assert.Equal((block.Type, block.Position, block.Payload, block.SchemaVersion),
                        (clonedBlock.Type, clonedBlock.Position, clonedBlock.Payload, clonedBlock.SchemaVersion));
                    if (block.Exercise is { } exercise)
                    {
                        var clonedExercise = Assert.IsType<Exercise>(clonedBlock.Exercise);
                        Assert.NotSame(exercise, clonedExercise);
                        Assert.Equal(map[exercise.Id], clonedExercise.Id);
                        Assert.Equal(clonedBlock.Id, clonedExercise.BlockId);
                        Assert.Equal((exercise.EvaluatorVersion, exercise.AnswerJson, exercise.Feedback, exercise.Required, exercise.MaxPoints),
                            (clonedExercise.EvaluatorVersion, clonedExercise.AnswerJson, clonedExercise.Feedback, clonedExercise.Required, clonedExercise.MaxPoints));
                    }
                    else Assert.Null(clonedBlock.Exercise);
                }
            }
        }

        var sourceRevision = source.Revision;
        var sourceLesson = source.DefaultSection!.Lessons[0];
        draft.EditLesson(map[sourceLesson.Id], "Changed", "New instruction", Guid.NewGuid(), Guid.NewGuid());
        Assert.Equal("Xin chào", sourceLesson.Title);
        Assert.Equal("Chào bạn", sourceLesson.InstructionText);
        Assert.Equal(sourceRevision, source.Revision);
        Assert.Equal(PublicationStatus.Published, source.Status);
        Assert.Equal(DateTimeOffset.UnixEpoch, source.PublishedAt);
        Assert.Throws<DomainException>(() => draft.Publish(DateTimeOffset.UnixEpoch, Guid.NewGuid()));
        draft.SubmitForReview(Guid.NewGuid());
        Assert.Equal(PublicationStatus.InReview, draft.Status);
    }

    [Fact]
    public void CloneRejectsNonPublishedSource()
    {
        var source = CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Title", ProficiencyLevel.A1, Guid.NewGuid());
        Assert.Equal("content.invalid_transition", Assert.Throws<DomainException>(() => source.CloneAsDraft(2, Guid.NewGuid(), Map(source))).Code);
        Assert.Equal(PublicationStatus.Draft, source.Status);
    }

    [Fact]
    public void CloneRejectsInvalidNumberRevisionAndPhysicalIdMapWithoutChangingSource()
    {
        var source = Published();
        var revision = source.Revision;
        var map = Map(source);
        Assert.Equal("content.invalid_version", Assert.Throws<DomainException>(() => source.CloneAsDraft(1, Guid.NewGuid(), map)).Code);
        Assert.Equal("content.invalid_revision", Assert.Throws<DomainException>(() => source.CloneAsDraft(2, revision, map)).Code);
        var missing = new Dictionary<Guid, Guid>(map);
        missing.Remove(source.Id);
        Assert.Equal("content.invalid_id", Assert.Throws<DomainException>(() => source.CloneAsDraft(2, Guid.NewGuid(), missing)).Code);
        var reused = new Dictionary<Guid, Guid>(map) { [source.Id] = source.Id };
        Assert.Equal("content.invalid_id", Assert.Throws<DomainException>(() => source.CloneAsDraft(2, Guid.NewGuid(), reused)).Code);
        var duplicate = new Dictionary<Guid, Guid>(map) { [source.Id] = map[source.Sections[0].Id] };
        Assert.Equal("content.invalid_id", Assert.Throws<DomainException>(() => source.CloneAsDraft(2, Guid.NewGuid(), duplicate)).Code);
        var empty = new Dictionary<Guid, Guid>(map) { [source.Id] = Guid.Empty };
        Assert.Equal("content.invalid_id", Assert.Throws<DomainException>(() => source.CloneAsDraft(2, Guid.NewGuid(), empty)).Code);
        Assert.Equal(revision, source.Revision);
        Assert.Equal(PublicationStatus.Published, source.Status);
        Assert.Equal(1, source.Number);
        Assert.Equal(3, source.Sections.Count);
    }

    private static Dictionary<Guid, Guid> Map(CourseVersion source)
    {
        var ids = new Dictionary<Guid, Guid> { [source.Id] = Guid.NewGuid() };
        foreach (var section in source.Sections)
        {
            ids.Add(section.Id, Guid.NewGuid());
            foreach (var lesson in section.Lessons)
            {
                ids.Add(lesson.Id, Guid.NewGuid());
                foreach (var block in lesson.Blocks)
                {
                    ids.Add(block.Id, Guid.NewGuid());
                    if (block.Exercise is { } exercise) ids.Add(exercise.Id, Guid.NewGuid());
                }
            }
        }
        return ids;
    }

    private static CourseVersion Published()
    {
        var course = CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Tiếng Việt", ProficiencyLevel.A2,
            Guid.NewGuid(), "Summary", "Objective", [Topic.FromSlug("speaking"), Topic.FromSlug("travel")]);
        var first = Guid.NewGuid();
        var defaultSection = Guid.NewGuid();
        course.AddLesson(first, "Xin chào", "Chào bạn", Guid.NewGuid(), null, defaultSection, Guid.NewGuid());
        course.RenameSection(defaultSection, "Mở đầu", "Greetings", Guid.NewGuid());
        var secondSection = Guid.NewGuid();
        var emptySection = Guid.NewGuid();
        course.AddSection(secondSection, "Practice", "Practice goal", Guid.NewGuid());
        course.AddSection(emptySection, "Empty", null, Guid.NewGuid());
        var second = Guid.NewGuid();
        var third = Guid.NewGuid();
        course.AddLesson(second, "Two", "Second", Guid.NewGuid(), secondSection, Guid.NewGuid(), Guid.NewGuid());
        course.AddLesson(third, "Three", "Third", Guid.NewGuid(), secondSection, Guid.NewGuid(), Guid.NewGuid());
        course.ReorderLessons(secondSection, [third, second], Guid.NewGuid());
        course.ReorderSections([secondSection, emptySection, defaultSection], Guid.NewGuid());
        course.AddExercise(first, ExerciseType.Mcq,
            """{"prompt":"What is 2 + 2?","options":[{"id":"a","text":"3"},{"id":"b","text":"4"}]}""",
            """{"correctOptionIds":["b"]}""", "Correct", 5, true, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        course.AddInstructionBlock(first, "More practice", Guid.NewGuid(), Guid.NewGuid());
        course.AddExercise(first, ExerciseType.Typing,
            """{"prompt":"Type Xin chào"}""", """{"expected":"Xin chào"}""", null, 2, false,
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        course.SubmitForReview(Guid.NewGuid());
        course.Approve(Guid.NewGuid(), Guid.NewGuid());
        course.Publish(DateTimeOffset.UnixEpoch, Guid.NewGuid());
        return course;
    }
}
