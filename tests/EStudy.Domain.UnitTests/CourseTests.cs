using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Retention;

namespace EStudy.Domain.UnitTests;

public sealed class CourseTests
{
    private static CourseVersion Create() => CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "English for travel", ProficiencyLevel.A1, Guid.NewGuid());
    [Fact]
    public void EmptyCourseCannotBeSubmitted()
    { var c = Create(); var rev = c.Revision; Assert.Throws<DomainException>(() => c.SubmitForReview(Guid.NewGuid())); Assert.Equal(PublicationStatus.Draft, c.Status); Assert.Equal(rev, c.Revision); }
    [Fact]
    public void AuthorCannotApproveOwnCourse()
    { var c = Create(); c.AddLesson(Guid.NewGuid(), "Hello", "Say hello", Guid.NewGuid()); c.SubmitForReview(Guid.NewGuid()); Assert.Throws<DomainException>(() => c.Approve(c.AuthorId, Guid.NewGuid())); Assert.Equal(PublicationStatus.InReview, c.Status); }
    [Fact]
    public void ApprovalRequiredAndPublishedVersionIsImmutable()
    { var c = Create(); Assert.Throws<DomainException>(() => c.Publish(DateTimeOffset.UnixEpoch, Guid.NewGuid())); c.AddLesson(Guid.NewGuid(), "Hello", "Say hello", Guid.NewGuid()); c.SubmitForReview(Guid.NewGuid()); c.Approve(Guid.NewGuid(), Guid.NewGuid()); c.Publish(DateTimeOffset.UnixEpoch, Guid.NewGuid()); Assert.Equal(PublicationStatus.Published, c.Status); Assert.Throws<DomainException>(() => c.AddLesson(Guid.NewGuid(), "Other", "Other", Guid.NewGuid())); Assert.Single(c.Lessons); }
    [Fact]
    public void ReviewReturnNeedsReasonAndAllowsResubmission()
    { var c = Create(); c.AddLesson(Guid.NewGuid(), "Hello", "Say hello", Guid.NewGuid()); c.SubmitForReview(Guid.NewGuid()); var reviewer = Guid.NewGuid(); Assert.Throws<DomainException>(() => c.RequestChanges(reviewer, " ", Guid.NewGuid())); c.RequestChanges(reviewer, "Add another lesson", Guid.NewGuid()); c.AddLesson(Guid.NewGuid(), "Bye", "Say bye", Guid.NewGuid()); c.SubmitForReview(Guid.NewGuid()); Assert.Null(c.ReviewNote); Assert.Equal(2, c.Lessons.Count); }
    [Fact]
    public void CreateWithSummaryObjectiveAndTopics()
    {
        var c = CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "English for travel", ProficiencyLevel.A1, Guid.NewGuid(),
            "  Travel English  ", "Introduce yourself", [Topic.FromSlug("speaking"), Topic.FromSlug("Travel")]);
        Assert.Equal(PublicationStatus.Draft, c.Status);
        Assert.Equal("Travel English", c.Summary);
        Assert.Equal("Introduce yourself", c.Objective);
        Assert.Equal(["speaking", "travel"], c.Topics.Select(t => t.Slug));
        Assert.Equal(["Speaking", "Travel"], c.Topics.Select(t => t.Name));
    }
    [Fact]
    public void EmptySummaryAndObjectiveBecomeNull()
    {
        var c = CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "English for travel", ProficiencyLevel.A1, Guid.NewGuid(), "   ", "", []);
        Assert.Null(c.Summary); Assert.Null(c.Objective); Assert.Empty(c.Topics);
    }
    [Fact]
    public void SummaryOver2000CharsIsRejected()
    {
        Assert.Throws<DomainException>(() => CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Title", ProficiencyLevel.A1, Guid.NewGuid(), new string('x', 2001)));
    }
    [Fact]
    public void ObjectiveOver1000CharsIsRejected()
    {
        Assert.Throws<DomainException>(() => CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Title", ProficiencyLevel.A1, Guid.NewGuid(), null, new string('x', 1001)));
    }
    [Fact]
    public void UnknownTopicIsRejected()
    {
        Assert.Throws<DomainException>(() => Topic.FromSlug("cooking"));
        Assert.False(Topic.TryFromSlug("cooking", out _));
        Assert.True(Topic.TryFromSlug("  Speaking ", out var topic));
        Assert.Equal("speaking", topic.Slug);
    }
    [Fact]
    public void MoreThanThreeTopicsIsRejected()
    {
        var topics = new[] { "grammar", "vocabulary", "speaking", "listening" }.Select(Topic.FromSlug).ToArray();
        Assert.Throws<DomainException>(() => CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Title", ProficiencyLevel.A1, Guid.NewGuid(), null, null, topics));
    }
    [Fact]
    public void DuplicateTopicsAreRejected()
    {
        Assert.Throws<DomainException>(() => CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Title", ProficiencyLevel.A1, Guid.NewGuid(), null, null, [Topic.FromSlug("grammar"), Topic.FromSlug("Grammar")]));
    }
    [Fact]
    public void AddingLessonUpdatesRootRevision()
    { var c = Create(); var next = Guid.NewGuid(); c.AddLesson(Guid.NewGuid(), "Hello", "Say hello", next); Assert.Equal(next, c.Revision); }
    [Theory]
    [InlineData(RecallRating.Again, 0, 10)]
    [InlineData(RecallRating.Hard, 1, 4320)]
    [InlineData(RecallRating.Good, 3, 20160)]
    [InlineData(RecallRating.Easy, 4, 43200)]
    public void ReviewUsesExplicitTime(RecallRating rating, int stage, int minutes)
    { var now = DateTimeOffset.UnixEpoch; var result = new ReviewSchedule(2, now).Rate(rating, now); Assert.Equal(stage, result.Stage); Assert.Equal(now.AddMinutes(minutes), result.DueAt); }
}
