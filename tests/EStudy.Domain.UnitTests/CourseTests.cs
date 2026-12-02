using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Retention;

namespace EStudy.Domain.UnitTests;
public sealed class CourseTests
{
    private static CourseVersion Create() => CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "English for travel", ProficiencyLevel.A1, Guid.NewGuid());
    [Fact] public void EmptyCourseCannotBeSubmitted()
    { var c = Create(); var rev = c.Revision; Assert.Throws<DomainException>(() => c.SubmitForReview(Guid.NewGuid())); Assert.Equal(PublicationStatus.Draft, c.Status); Assert.Equal(rev, c.Revision); }
    [Fact] public void AuthorCannotApproveOwnCourse()
    { var c = Create(); c.AddLesson(Guid.NewGuid(), "Hello", "Say hello", Guid.NewGuid()); c.SubmitForReview(Guid.NewGuid()); Assert.Throws<DomainException>(() => c.Approve(c.AuthorId, Guid.NewGuid())); Assert.Equal(PublicationStatus.InReview, c.Status); }
    [Fact] public void ApprovalRequiredAndPublishedVersionIsImmutable()
    { var c = Create(); Assert.Throws<DomainException>(() => c.Publish(DateTimeOffset.UnixEpoch, Guid.NewGuid())); c.AddLesson(Guid.NewGuid(), "Hello", "Say hello", Guid.NewGuid()); c.SubmitForReview(Guid.NewGuid()); c.Approve(Guid.NewGuid(), Guid.NewGuid()); c.Publish(DateTimeOffset.UnixEpoch, Guid.NewGuid()); Assert.Equal(PublicationStatus.Published, c.Status); Assert.Throws<DomainException>(() => c.AddLesson(Guid.NewGuid(), "Other", "Other", Guid.NewGuid())); Assert.Single(c.Lessons); }
    [Fact] public void ReviewReturnNeedsReasonAndAllowsResubmission()
    { var c = Create(); c.AddLesson(Guid.NewGuid(), "Hello", "Say hello", Guid.NewGuid()); c.SubmitForReview(Guid.NewGuid()); var reviewer = Guid.NewGuid(); Assert.Throws<DomainException>(() => c.RequestChanges(reviewer, " ", Guid.NewGuid())); c.RequestChanges(reviewer, "Add another lesson", Guid.NewGuid()); c.AddLesson(Guid.NewGuid(), "Bye", "Say bye", Guid.NewGuid()); c.SubmitForReview(Guid.NewGuid()); Assert.Null(c.ReviewNote); Assert.Equal(2, c.Lessons.Count); }
    [Fact] public void AddingLessonUpdatesRootRevision()
    { var c = Create(); var next = Guid.NewGuid(); c.AddLesson(Guid.NewGuid(), "Hello", "Say hello", next); Assert.Equal(next, c.Revision); }
    [Theory] [InlineData(RecallRating.Again, 0, 10)] [InlineData(RecallRating.Hard, 1, 4320)] [InlineData(RecallRating.Good, 3, 20160)] [InlineData(RecallRating.Easy, 4, 43200)]
    public void ReviewUsesExplicitTime(RecallRating rating, int stage, int minutes)
    { var now = DateTimeOffset.UnixEpoch; var result = new ReviewSchedule(2, now).Rate(rating, now); Assert.Equal(stage, result.Stage); Assert.Equal(now.AddMinutes(minutes), result.DueAt); }
}