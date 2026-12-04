using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Engagement;
using EStudy.Domain.Content;
using EStudy.Domain.Curricula;
using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;
using EStudy.Domain.Retention;
using EStudy.Infrastructure.Retention;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class DailyPlanStore(StudyDbContext db, StudyDayStore studyDays, TimeProvider clock) : IDailyPlanStore
{
    private DbSet<DailyPlanRow> Plans => db.Set<DailyPlanRow>();
    private DbSet<DailyPlanReceipt> Receipts => db.Set<DailyPlanReceipt>();
    private IQueryable<Enrollment> Owned(Guid learnerId) => db.Enrollments.AsNoTracking().Where(e => e.UserId == learnerId);
    private IQueryable<CourseVersion> AvailableVersions => db.CourseVersions.AsNoTracking().Where(v =>
        v.Status == PublicationStatus.Published && !db.Set<CourseVersionAccessBlock>().Any(b => b.CourseVersionId == v.Id));
    private IQueryable<Session> OwnedSessions(Guid learnerId) => db.Sessions.AsNoTracking()
        .Where(s => Owned(learnerId).Any(e => e.Id == s.EnrollmentId && e.CourseVersionId == s.CourseVersionId));
    private IQueryable<Session> OpenSessions(Guid learnerId) => OwnedSessions(learnerId).Where(s =>
        s.EndedAt == null && (s.Status == SessionStatus.Active || s.Status == SessionStatus.Paused) &&
        Owned(learnerId).Any(e => e.Id == s.EnrollmentId && e.Status != EnrollmentStatus.Withdrawn) &&
        AvailableVersions.Any(v => v.Id == s.CourseVersionId));
    private IQueryable<LearnerVocabulary> Bank(Guid learnerId) => db.Set<LearnerVocabulary>().AsNoTracking().Where(v => v.UserId == learnerId);
    private IQueryable<CurriculumItem> SelectedItems(Guid learnerId, DateTimeOffset now) =>
        db.Set<CurriculumItem>().AsNoTracking().Where(i =>
            db.Set<LearnerPathSelection>().Any(s => s.LearnerId == learnerId && s.EndedAt == null && s.CurriculumVersionId == i.CurriculumVersionId) &&
            db.Set<CurriculumVersion>().Any(v => v.Id == i.CurriculumVersionId && v.PublishedAt <= now));

    public async Task<DailyPlanView> GetAsync(Guid learnerId, DateOnly? date, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var currentDate = (await studyDays.CurrentAsync(learnerId, now, ct)).Date;
        var requested = date ?? currentDate;
        var plan = await Plans.AsNoTracking().SingleOrDefaultAsync(p => p.LearnerId == learnerId && p.Date == requested, ct);
        return new(learnerId, requested, plan is null ? null : await ViewAsync(plan, now, ct));
    }

    public async Task<DailyPlanView> ChangeAsync(Guid learnerId, DailyPlanInput input, bool regenerate, CancellationToken ct)
    {
        // Same transaction lock as study-day settings, completion and SRS commits.
        await using var tx = await studyDays.BeginAsync(learnerId, ct);
        var now = clock.GetUtcNow();
        var replay = await Receipts.AsNoTracking().SingleOrDefaultAsync(x => x.LearnerId == learnerId && x.RequestId == input.RequestId, ct);
        if (replay is not null)
        {
            if (replay.Date != input.ExpectedDate || replay.ExpectedRevision != input.ExpectedRevision)
                throw new UseCaseException(409, "plan.request_conflict", "Request ID was already used.");
            var recorded = await Plans.AsNoTracking().SingleAsync(p => p.Id == replay.PlanId && p.LearnerId == learnerId, ct);
            return new(learnerId, recorded.Date, await ViewAsync(recorded, now, ct));
        }
        var day = await studyDays.StageDayAsync(learnerId, now, ct);
        if (day.Date != input.ExpectedDate)
            throw new UseCaseException(409, "plan.day_changed", "Study day changed. Reload.");
        var plan = await Plans.SingleOrDefaultAsync(p => p.LearnerId == learnerId && p.Date == day.Date, ct);
        if (regenerate && (plan is null || plan.Revision != input.ExpectedRevision))
            throw new UseCaseException(409, "plan.revision_changed", "Plan changed. Reload.");
        if (plan is null || regenerate)
        {
            var previous = plan is null ? Array.Empty<PlanTask>() : await ProjectAsync(plan, now, ct);
            var candidates = await CandidatesAsync(learnerId, now, ct);
            if (plan is null)
            {
                plan = new DailyPlanRow(learnerId, day);
                Plans.Add(plan);
            }
            if (plan.PlannerVersion != DailyPlanner.Version || plan.DurationVersion != PlanDurationV1.Version)
                throw new UseCaseException(409, "plan.version_unavailable", "Pinned planner version is unavailable.");
            var selection = DailyPlanner.Select(plan.GoalMinutes * 60, candidates, previous, now);
            plan.Replace(JsonSerializer.Serialize(selection));
        }
        Receipts.Add(new DailyPlanReceipt(learnerId, input.RequestId, plan.Id, day.Date, input.ExpectedRevision));
        await db.SaveChangesAsync(ct);
        var view = await ViewAsync(plan, now, ct);
        await tx.CommitAsync(ct);
        return new(learnerId, day.Date, view);
    }

    public async Task<DailyPlanLaunch> ResolveAsync(Guid learnerId, Guid planId, Guid taskId, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var plan = await Plans.AsNoTracking().SingleOrDefaultAsync(p => p.Id == planId && p.LearnerId == learnerId, ct);
        if (plan is null || now < plan.StartUtc || now >= plan.EndUtc) throw NotFound();
        var task = (await ProjectAsync(plan, now, ct)).SingleOrDefault(t => t.Id == taskId);
        if (task is null || task.Status is not ("Pending" or "InProgress")) throw NotFound();
        var target = task.Target;
        Guid? open = null;
        string? meaning = null;
        if (target.Kind == PlanTaskKind.DueReview)
        {
            meaning = await (from item in Bank(learnerId)
                             join entry in db.Set<VocabularyEntry>().AsNoTracking() on item.EntryId equals entry.Id
                             where item.Id == target.TargetId && item.Revision == target.CycleRevision &&
                                 !item.IsSuspended && entry.RetiredAt == null && item.DueAt <= now
                             select entry.Meaning).SingleOrDefaultAsync(ct);
            if (meaning is null) throw NotFound();
        }
        else if (target.Kind == PlanTaskKind.NewVocabulary)
        {
            meaning = await AuthoredVocabulary.Active(db).Where(e => e.Id == target.TargetId)
                .Select(e => e.Meaning).SingleOrDefaultAsync(ct);
            if (meaning is null) throw NotFound();
        }
        else
        {
            open = await OpenSessions(learnerId).Where(s => s.CourseVersionId == target.CourseVersionId &&
                s.LessonId == target.LessonId && (target.Kind != PlanTaskKind.Resume || s.Id == target.TargetId))
                .Select(s => (Guid?)s.Id).FirstOrDefaultAsync(ct);
            var enrollment = await Owned(learnerId).Where(e => e.CourseVersionId == target.CourseVersionId &&
                e.Status != EnrollmentStatus.Withdrawn).Select(e => (Guid?)e.Id).SingleOrDefaultAsync(ct);
            target = target with { EnrollmentId = enrollment };
        }
        return new(learnerId, planId, taskId, target, open, meaning);
    }

    private static UseCaseException NotFound() => new(404, "plan.task_not_found", "Task is not available.");
    private static PlanSelection Read(DailyPlanRow row) => JsonSerializer.Deserialize<PlanSelection>(row.StateJson)
        ?? throw new InvalidOperationException("Invalid stored plan.");
    private async Task<DailyPlanDetail> ViewAsync(DailyPlanRow row, DateTimeOffset now, CancellationToken ct)
    {
        var tasks = await ProjectAsync(row, now, ct);
        var seconds = tasks.Where(t => t.Status != "Unavailable").Sum(t => t.Target.Seconds!.Value);
        var state = seconds == 0 ? "Empty" : seconds < row.GoalMinutes * 60 ? "Partial" : "Full";
        // Unavailable resources are retained as history without current content/launch details.
        var safe = tasks.Select(t => t.Status == "Unavailable" ? t with
        { Target = t.Target with { Title = "Học liệu không khả dụng" } } : t).ToArray();
        return new(row.Id, row.Revision, row.Date, row.TimeZoneId, row.GoalMinutes, row.StartUtc, row.EndUtc,
            row.PlannerVersion, row.DurationVersion, state, seconds, safe, Read(row).Skipped);
    }

    private async Task<PlanTask[]> ProjectAsync(DailyPlanRow row, DateTimeOffset now, CancellationToken ct)
    {
        var output = new List<PlanTask>();
        foreach (var task in Read(row).Tasks)
        {
            if (task.Status is "Completed" or "Unavailable") { output.Add(task); continue; }
            var target = task.Target;
            Guid? fact;
            if (target.Kind == PlanTaskKind.DueReview)
                fact = await db.Set<ReviewLog>().AsNoTracking().Where(l => l.LearnerVocabularyId == target.TargetId &&
                    l.PreviousRevision == target.CycleRevision && l.ReviewedAt >= task.AddedAt && l.ReviewedAt < row.EndUtc &&
                    Bank(row.LearnerId).Any(v => v.Id == l.LearnerVocabularyId)).Select(l => (Guid?)l.Id).SingleOrDefaultAsync(ct);
            else if (target.Kind == PlanTaskKind.NewVocabulary)
                fact = await Bank(row.LearnerId).Where(v => v.EntryId == target.TargetId && v.AddedAt >= task.AddedAt &&
                    v.AddedAt < row.EndUtc).Select(v => (Guid?)v.Id).SingleOrDefaultAsync(ct);
            else
                fact = await OwnedSessions(row.LearnerId).Where(s => s.CourseVersionId == target.CourseVersionId &&
                    s.LessonId == target.LessonId && s.Status == SessionStatus.Completed && s.Completion != null &&
                    s.CompletedAt >= task.AddedAt && s.CompletedAt < row.EndUtc &&
                    (target.Kind != PlanTaskKind.Resume || s.Id == target.TargetId))
                    .OrderBy(s => s.CompletedAt).ThenBy(s => s.Id).Select(s => (Guid?)s.Id).FirstOrDefaultAsync(ct);
            if (fact is not null) { output.Add(task with { Status = "Completed", CompletionFactId = fact, Reason = null }); continue; }
            if (!await AvailableAsync(row.LearnerId, target, now, ct))
            {
                output.Add(task with { Status = "Unavailable", Reason = "resource_unavailable" });
                continue;
            }
            var inProgress = target.LessonId.HasValue && await OpenSessions(row.LearnerId).AnyAsync(s =>
                s.CourseVersionId == target.CourseVersionId && s.LessonId == target.LessonId &&
                (target.Kind != PlanTaskKind.Resume || s.Id == target.TargetId), ct);
            output.Add(task with { Status = inProgress ? "InProgress" : "Pending", Reason = null });
        }
        return output.ToArray();
    }

    private async Task<bool> AvailableAsync(Guid learnerId, PlanCandidate t, DateTimeOffset now, CancellationToken ct)
    {
        if (t.Kind == PlanTaskKind.DueReview)
            return await Bank(learnerId).AnyAsync(v => v.Id == t.TargetId && v.Revision == t.CycleRevision &&
                !v.IsSuspended && v.DueAt <= now && db.Set<VocabularyEntry>().Any(e => e.Id == v.EntryId && e.RetiredAt == null), ct);
        if (t.CurriculumItemId.HasValue && !await SelectedItems(learnerId, now).AnyAsync(i => i.Id == t.CurriculumItemId &&
            i.CurriculumVersionId == t.CurriculumVersionId && i.ChapterId == t.ChapterId, ct)) return false;
        if (t.Kind == PlanTaskKind.NewVocabulary)
            return await (from item in SelectedItems(learnerId, now)
                          join vocabGroup in db.Set<VocabularyGroupRow>() on item.VocabularyGroupId equals (Guid?)vocabGroup.Id
                          join collection in db.Set<VocabularyCollectionRow>() on vocabGroup.CollectionId equals collection.Id
                          join membership in db.Set<VocabularyGroupEntryRow>() on vocabGroup.Id equals membership.GroupId
                          join entry in AuthoredVocabulary.Active(db) on membership.EntryId equals entry.Id
                          where item.Id == t.CurriculumItemId && item.VocabularyCollectionId == collection.Id &&
                              collection.IsPublished && entry.LanguageCode == "en" && entry.Id == t.TargetId &&
                              !Bank(learnerId).Any(v => v.EntryId == entry.Id)
                          select entry.Id).AnyAsync(ct);
        if (!await AvailableVersions.AnyAsync(v => v.Id == t.CourseVersionId && v.Lessons.Any(l => l.Id == t.LessonId), ct))
            return false;
        if (t.Kind == PlanTaskKind.Resume)
            return await OpenSessions(learnerId).AnyAsync(s => s.Id == t.TargetId && s.CourseVersionId == t.CourseVersionId &&
                s.LessonId == t.LessonId && s.EnrollmentId == t.EnrollmentId, ct);
        var owned = await Owned(learnerId).Where(e => e.CourseVersionId == t.CourseVersionId).SingleOrDefaultAsync(ct);
        if (owned is not null) return owned.Status != EnrollmentStatus.Withdrawn && (!t.EnrollmentId.HasValue || t.EnrollmentId == owned.Id);
        return t.Kind == PlanTaskKind.CurriculumLesson && await db.Set<PublicationWindow>().AnyAsync(w =>
            w.CourseVersionId == t.CourseVersionId && w.EndedAt == null, ct);
    }

    private static string LessonScope(Guid version, Guid lesson) => $"lesson:{version:D}:{lesson:D}";
    private async Task<int?> LessonSeconds(Guid lesson, CancellationToken ct)
    {
        // Current authored schemas have no duration metadata field. Only validated v1 activity types are supported.
        var schemas = await db.ContentBlocks.AsNoTracking().Where(b => b.LessonId == lesson)
            .OrderBy(b => b.Position).Select(b => b.SchemaVersion).ToListAsync(ct);
        return PlanDurationV1.Lesson(schemas.Select(s => PlanDurationV1.Activity(s)));
    }

    private async Task<List<PlanCandidate>> CandidatesAsync(Guid learnerId, DateTimeOffset now, CancellationToken ct)
    {
        var result = new List<PlanCandidate>();
        var open = await OpenSessions(learnerId).OrderByDescending(s => s.LastActivityAt).ThenBy(s => s.Id)
            .Include(s => s.Activities).Include(s => s.AnswerSubmissions).AsSplitQuery().ToListAsync(ct);
        foreach (var s in open)
        {
            var remaining = s.Activities.Where(a => a.Type == BlockType.Instruction
                ? a.AcknowledgedAt == null && (a.RequiresAcknowledgment || a.Position > s.Cursor)
                : !s.AnswerSubmissions.Any(x => x.ExerciseId == a.ExerciseId));
            var seconds = s.SnapshotVersion == 1 ? PlanDurationV1.Lesson(remaining.Select(a => PlanDurationV1.Activity(a.SchemaVersion))) : null;
            result.Add(new(PlanTaskKind.Resume, LessonScope(s.CourseVersionId, s.LessonId), s.LessonTitle, seconds,
                s.Id, s.CourseVersionId, s.LessonId, s.EnrollmentId));
        }
        // Assignment source intentionally absent until TG-05; no placeholder task.
        var due = await (from item in Bank(learnerId)
                         join entry in db.Set<VocabularyEntry>().AsNoTracking() on item.EntryId equals entry.Id
                         where !item.IsSuspended && item.DueAt <= now && entry.RetiredAt == null
                         orderby item.DueAt, entry.Id, item.Id
                         select new { item.Id, item.Revision, entry.DisplayTerm }).ToListAsync(ct);
        foreach (var item in due)
            result.Add(new(PlanTaskKind.DueReview, $"review:{item.Id:D}:{item.Revision:D}", item.DisplayTerm,
                PlanDurationV1.DueReviewSeconds, item.Id, CycleRevision: item.Revision));
        var items = await (from item in SelectedItems(learnerId, now)
                           join chapter in db.Set<CurriculumChapter>().AsNoTracking() on item.ChapterId equals chapter.Id
                           orderby chapter.Position, item.Position, item.Id
                           select item).ToListAsync(ct);
        var complete = await OwnedSessions(learnerId).Where(s => s.Status == SessionStatus.Completed && s.Completion != null)
            .Select(s => new { s.CourseVersionId, s.LessonId }).Distinct().ToListAsync(ct);
        var completed = complete.Select(x => (x.CourseVersionId, x.LessonId)).ToHashSet();
        var enrollments = await Owned(learnerId).ToListAsync(ct);
        foreach (var item in items)
        {
            if (item.Kind == CurriculumResourceKind.VocabularyGroup)
            {
                var entries = await (from vocabGroup in db.Set<VocabularyGroupRow>().AsNoTracking()
                                     join collection in db.Set<VocabularyCollectionRow>().AsNoTracking() on vocabGroup.CollectionId equals collection.Id
                                     join membership in db.Set<VocabularyGroupEntryRow>().AsNoTracking() on vocabGroup.Id equals membership.GroupId
                                     join entry in AuthoredVocabulary.Active(db) on membership.EntryId equals entry.Id
                                     where vocabGroup.Id == item.VocabularyGroupId && collection.Id == item.VocabularyCollectionId &&
                                         collection.IsPublished && entry.LanguageCode == "en" &&
                                         !Bank(learnerId).Any(v => v.EntryId == entry.Id)
                                     orderby membership.Position, entry.Id
                                     select new { entry.Id, entry.DisplayTerm }).ToListAsync(ct);
                foreach (var entry in entries)
                    result.Add(new(PlanTaskKind.NewVocabulary, $"new:{entry.Id:D}", entry.DisplayTerm, PlanDurationV1.NewVocabularySeconds,
                        entry.Id, CurriculumVersionId: item.CurriculumVersionId, ChapterId: item.ChapterId, CurriculumItemId: item.Id));
                continue;
            }
            if (item.CourseVersionId is not Guid versionId || item.LessonId is not Guid lessonId || completed.Contains((versionId, lessonId))) continue;
            var enrollment = enrollments.SingleOrDefault(e => e.CourseVersionId == versionId);
            if (enrollment?.Status == EnrollmentStatus.Withdrawn) continue;
            var title = await AvailableVersions.Where(v => v.Id == versionId &&
                (item.Kind != CurriculumResourceKind.GrammarLesson || v.Topics.Any(t => t.Slug == "grammar")) &&
                (enrollment != null || db.Set<PublicationWindow>().Any(w => w.CourseVersionId == v.Id && w.EndedAt == null)))
                .SelectMany(v => v.Lessons).Where(l => l.Id == lessonId).Select(l => l.Title).SingleOrDefaultAsync(ct);
            if (title is null) continue;
            result.Add(new(PlanTaskKind.CurriculumLesson, LessonScope(versionId, lessonId), title,
                await LessonSeconds(lessonId, ct), lessonId, versionId, lessonId, enrollment?.Id,
                CurriculumVersionId: item.CurriculumVersionId, ChapterId: item.ChapterId, CurriculumItemId: item.Id));
        }
        var activity = await OwnedSessions(learnerId).GroupBy(s => s.EnrollmentId)
            .Select(g => new { Id = g.Key, Last = g.Max(s => s.LastActivityAt) }).ToDictionaryAsync(x => x.Id, x => x.Last, ct);
        foreach (var enrollment in enrollments.Where(e => e.Status != EnrollmentStatus.Withdrawn)
            .OrderByDescending(e => activity.GetValueOrDefault(e.Id)).ThenByDescending(e => e.EnrolledAt).ThenBy(e => e.Id))
        {
            var lessons = await (from l in db.Set<Lesson>().AsNoTracking()
                                 join section in db.Sections.AsNoTracking() on l.SectionId equals section.Id
                                 where EF.Property<Guid>(l, "CourseVersionId") == enrollment.CourseVersionId &&
                                     AvailableVersions.Any(v => v.Id == enrollment.CourseVersionId)
                                 orderby section.Position, l.Position, l.Id
                                 select new { l.Id, l.Title }).ToListAsync(ct);
            foreach (var lesson in lessons.Where(l => !completed.Contains((enrollment.CourseVersionId, l.Id))))
                result.Add(new(PlanTaskKind.EnrollmentLesson, LessonScope(enrollment.CourseVersionId, lesson.Id), lesson.Title,
                    await LessonSeconds(lesson.Id, ct), lesson.Id, enrollment.CourseVersionId, lesson.Id, enrollment.Id));
        }
        return result;
    }
}
