using EStudy.Domain.Common;

namespace EStudy.Domain.Engagement;

// Persist the window along with its date, timezone and goal; never resolve
// an existing row again using the learner's current Settings.
public sealed record StudyDayWindow
{
    private StudyDayWindow(DateOnly date, string timeZoneId, int goalMinutes,
        DateTimeOffset startUtc, DateTimeOffset endUtc)
    {
        Date = date;
        TimeZoneId = timeZoneId;
        GoalMinutes = goalMinutes;
        StartUtc = startUtc;
        EndUtc = endUtc;
    }

    public DateOnly Date { get; }
    public string TimeZoneId { get; }
    public int GoalMinutes { get; }
    public DateTimeOffset StartUtc { get; }
    public DateTimeOffset EndUtc { get; }

    // Zone must come from the validated IANA profile catalogue.
    public static StudyDayWindow Pin(DateTimeOffset observedAt, TimeZoneInfo zone, int goalMinutes)
    {
        if (goalMinutes is < 5 or > 180)
            throw new DomainException("engagement.invalid_goal", "Goal must be 5–180 minutes.");
        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(observedAt, zone).DateTime);
        return new(date, zone.Id, goalMinutes, Midnight(date, zone), Midnight(date.AddDays(1), zone));
    }

    public bool Contains(DateTimeOffset instant) => instant >= StartUtc && instant < EndUtc;

    private static DateTimeOffset Midnight(DateOnly date, TimeZoneInfo zone)
    {
        var local = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        // Do not silently pick a policy for skipped or repeated midnight.
        // These rare calendar boundaries need an explicit rollout decision.
        if (zone.IsInvalidTime(local) || zone.IsAmbiguousTime(local))
            throw new DomainException("engagement.unsupported_boundary", "Local midnight is ambiguous or missing.");
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, zone), TimeSpan.Zero);
    }
}

// Server-observed, half-open interval. Never construct from client duration.
// The caller must first validate session ownership and active state.
public sealed record ObservedStudyInterval
{
    private ObservedStudyInterval(DateTimeOffset startUtc, DateTimeOffset endUtc)
    {
        StartUtc = startUtc;
        EndUtc = endUtc;
    }

    public DateTimeOffset StartUtc { get; }
    public DateTimeOffset EndUtc { get; }

    public static ObservedStudyInterval Between(DateTimeOffset previousObservation, DateTimeOffset observation)
    {
        var start = previousObservation.ToUniversalTime();
        var end = observation.ToUniversalTime();
        if (end < start)
            throw new DomainException("engagement.clock_regression", "Observation cannot precede its start.");
        if (end - start > TimeSpan.FromSeconds(120))
            end = start.AddSeconds(120);
        return new(start, end);
    }
}

public static class StudyTime
{
    // Clip to the persisted day, union across all devices and only then
    // truncate fractional seconds. Replayed and overlapping intervals add no time.
    public static long ActiveSeconds(StudyDayWindow day, IEnumerable<ObservedStudyInterval> observations)
    {
        var intervals = observations
            .Select(i => (Start: i.StartUtc > day.StartUtc ? i.StartUtc : day.StartUtc,
                End: i.EndUtc < day.EndUtc ? i.EndUtc : day.EndUtc))
            .Where(i => i.End > i.Start)
            .OrderBy(i => i.Start)
            .ToArray();
        long ticks = 0;
        var cursor = day.StartUtc;
        foreach (var (start, end) in intervals)
        {
            var uncoveredStart = start > cursor ? start : cursor;
            if (end <= uncoveredStart)
                continue;
            ticks += (end - uncoveredStart).Ticks;
            cursor = end;
        }
        return ticks / TimeSpan.TicksPerSecond;
    }
}

public static class Streak
{
    // Projection only: qualification policy and today's grace window are
    // not decided here. The caller supplies the explicitly qualified dates
    // and the end date of the requested consecutive run.
    public static int CountEndingOn(IEnumerable<DateOnly> qualifiedDates, DateOnly endDate)
    {
        var dates = qualifiedDates.ToHashSet();
        var count = 0;
        var date = endDate;
        while (dates.Contains(date))
        {
            count++;
            if (date == DateOnly.MinValue)
                break;
            date = date.AddDays(-1);
        }
        return count;
    }
}
