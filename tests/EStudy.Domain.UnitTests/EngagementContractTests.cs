using EStudy.Domain.Common;
using EStudy.Domain.Engagement;
using EStudy.Domain.Retention;

namespace EStudy.Domain.UnitTests;

public sealed class EngagementContractTests
{
    private static readonly Guid LogicalLesson = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid ReviewLog = Guid.Parse("00000000-0000-0000-0000-000000000002");
    private static readonly DateTimeOffset At = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Retake_and_clone_facts_with_same_logical_lesson_have_same_key()
    {
        // Snapshot IDs and attempt IDs are intentionally not part of the grant contract.
        var first = XpGrant.LessonCompleted(LogicalLesson);
        var replay = XpGrant.LessonCompleted(LogicalLesson);
        Assert.Equal(first, replay);
        Assert.Equal(20, first.Delta);
        Assert.Equal($"lesson-complete:{LogicalLesson:D}", first.SourceKey);
        Assert.NotEqual(first.SourceKey, XpGrant.LessonCompleted(ReviewLog).SourceKey);
        Assert.Throws<DomainException>(() => XpGrant.LessonCompleted(Guid.Empty));
    }

    [Fact]
    public void First_perfect_uses_independent_logical_key_only_for_eligible_fact()
    {
        Assert.Null(XpGrant.LessonPerfect(LogicalLesson, false));
        var perfect = Assert.IsType<XpGrant>(XpGrant.LessonPerfect(LogicalLesson, true));
        Assert.Equal(10, perfect.Delta);
        Assert.NotEqual(XpGrant.LessonCompleted(LogicalLesson).SourceKey, perfect.SourceKey);
        Assert.Equal(perfect, XpGrant.LessonPerfect(LogicalLesson, true));
    }

    [Theory]
    [InlineData(RecallRating.Hard)]
    [InlineData(RecallRating.Good)]
    [InlineData(RecallRating.Easy)]
    public void Due_boundary_is_inclusive_early_review_is_not_eligible(RecallRating rating)
    {
        Assert.Null(XpGrant.Review(ReviewLog, At, At.AddTicks(-1), rating));
        var grant = Assert.IsType<XpGrant>(XpGrant.Review(ReviewLog, At, At, rating));
        Assert.Equal(2, grant.Delta);
        Assert.Equal(grant, XpGrant.Review(ReviewLog, At, At, rating));
        Assert.NotEqual(grant.SourceKey, XpGrant.Review(LogicalLesson, At, At, rating)!.SourceKey);
    }

    [Fact]
    public void Again_is_not_eligible_even_when_due()
    {
        Assert.Null(XpGrant.Review(ReviewLog, At, At.AddMinutes(1), RecallRating.Again));
        Assert.Throws<DomainException>(() => XpGrant.Review(ReviewLog, At, At, (RecallRating)99));
    }

    [Fact]
    public void Daily_goal_candidate_is_unique_by_date_and_uses_pinned_threshold()
    {
        var day = StudyDayWindow.Pin(At, TimeZoneInfo.Utc, 5);
        Assert.Null(XpGrant.DailyGoal(day, 299));
        var grant = Assert.IsType<XpGrant>(XpGrant.DailyGoal(day, 300));
        Assert.Equal(15, grant.Delta);
        Assert.Equal("daily-goal:2026-12-03", grant.SourceKey);
        Assert.Equal(grant, XpGrant.DailyGoal(day, 900));
        Assert.NotEqual(grant.SourceKey, XpGrant.DailyGoal(StudyDayWindow.Pin(At.AddDays(1), TimeZoneInfo.Utc, 5), 300)!.SourceKey);
    }

    [Fact]
    public void Overlap_and_replay_are_unioned_across_devices()
    {
        var day = StudyDayWindow.Pin(At, TimeZoneInfo.Utc, 5);
        var a = ObservedStudyInterval.Between(At, At.AddSeconds(90));
        var b = ObservedStudyInterval.Between(At.AddSeconds(30), At.AddSeconds(150));
        var nested = ObservedStudyInterval.Between(At.AddSeconds(40), At.AddSeconds(50));
        Assert.Equal(150L, StudyTime.ActiveSeconds(day, [b, a, nested, a]));
    }

    [Fact]
    public void Idle_cap_and_clock_regression_are_deterministic()
    {
        var day = StudyDayWindow.Pin(At, TimeZoneInfo.Utc, 5);
        var exact = ObservedStudyInterval.Between(At, At.AddSeconds(120));
        var late = ObservedStudyInterval.Between(At, At.AddHours(1));
        Assert.Equal(exact, late);
        Assert.Equal(120L, StudyTime.ActiveSeconds(day, [late]));
        Assert.Throws<DomainException>(() => ObservedStudyInterval.Between(At, At.AddTicks(-1)));
    }

    [Fact]
    public void Local_midnight_splits_intervals_without_duplicate_seconds()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
        var midnight = new DateTimeOffset(2026, 12, 3, 17, 0, 0, TimeSpan.Zero);
        var before = StudyDayWindow.Pin(midnight.AddSeconds(-1), zone, 15);
        var after = StudyDayWindow.Pin(midnight, zone, 15);
        var interval = ObservedStudyInterval.Between(midnight.AddSeconds(-60), midnight.AddSeconds(60));
        Assert.Equal(new DateOnly(2026, 12, 3), before.Date);
        Assert.Equal(new DateOnly(2026, 12, 4), after.Date);
        Assert.False(before.Contains(midnight));
        Assert.True(after.Contains(midnight));
        Assert.Equal(before.EndUtc, after.StartUtc);
        Assert.Equal(60L, StudyTime.ActiveSeconds(before, [interval]));
        Assert.Equal(60L, StudyTime.ActiveSeconds(after, [interval]));
    }

    [Theory]
    [InlineData(3, 8, 23)]
    [InlineData(11, 1, 25)]
    public void New_york_dst_days_have_actual_elapsed_length(int month, int day, int hours)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        var window = StudyDayWindow.Pin(new DateTimeOffset(2026, month, day, 12, 0, 0, TimeSpan.Zero), zone, 15);
        Assert.Equal(TimeSpan.FromHours(hours), window.EndUtc - window.StartUtc);
    }

    [Fact]
    public void Previously_pinned_day_retains_goal_and_timezone_after_settings_change()
    {
        var old = StudyDayWindow.Pin(At, TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh"), 5);
        var changed = StudyDayWindow.Pin(At, TimeZoneInfo.FindSystemTimeZoneById("America/New_York"), 15);
        Assert.NotEqual(old.EndUtc, changed.EndUtc);
        Assert.NotNull(XpGrant.DailyGoal(old, 300));
        Assert.Null(XpGrant.DailyGoal(changed, 300));
        Assert.Equal("Asia/Ho_Chi_Minh", old.TimeZoneId);
    }

    [Fact]
    public void Streak_projection_counts_distinct_consecutive_qualified_dates_and_stops_at_gap()
    {
        var end = new DateOnly(2026, 12, 3);
        DateOnly[] qualified = [end, end, end.AddDays(-1), end.AddDays(-3)];
        Assert.Equal(2, Streak.CountEndingOn(qualified, end));
        Assert.Equal(0, Streak.CountEndingOn(qualified, end.AddDays(1)));
        Assert.Equal(0, Streak.CountEndingOn([], end));
    }
}
