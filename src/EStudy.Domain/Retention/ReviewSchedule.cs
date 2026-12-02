using EStudy.Domain.Common;

namespace EStudy.Domain.Retention;

public enum RecallRating { Again, Hard, Good, Easy }

// Pure policy, no persistence or ambient time. Proposed MVP schedule, not FSRS.
public sealed record ReviewSchedule
{
    private static readonly int[] Days = [1, 3, 7, 14, 30, 60, 90];
    public int Stage { get; }
    public DateTimeOffset DueAt { get; }
    public ReviewSchedule(int stage, DateTimeOffset dueAt)
    {
        if (stage is < 0 or > 6) throw new DomainException("review.invalid_stage", "Stage must be 0–6.");
        Stage = stage; DueAt = dueAt;
    }
    public ReviewSchedule Rate(RecallRating rating, DateTimeOffset now)
    {
        var next = rating switch { RecallRating.Again => 0, RecallRating.Hard => Math.Max(0, Stage - 1),
            RecallRating.Good => Math.Min(6, Stage + 1), RecallRating.Easy => Math.Min(6, Stage + 2),
            _ => throw new DomainException("review.invalid_rating", "Invalid rating.") };
        return new(next, rating == RecallRating.Again ? now.AddMinutes(10) : now.AddDays(Days[next]));
    }
}