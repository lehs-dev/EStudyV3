using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Content;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed class AcademicStaff(StudyDbContext db, AcademicCatalog catalog,
    UserManager<IdentityUser<Guid>> users, ICourseRepository courses, TimeProvider clock)
{
    public sealed record AssignmentInput(Guid CourseVersionId, Guid LearnerId, string Title,
        string Instructions, string ActivityId, DateTimeOffset DueAt, Guid RequestId);
    public sealed record SuspensionInput(Guid Revision, bool Suspend, string Reason);
    public sealed record RoleInput(bool? CanCreateCourses);
    public sealed record DecisionInput(Guid Revision, bool Approve, string? Reason);
    public sealed record AnnouncementInput(string Announcement);

    public async Task<object> TeacherDashboardAsync(Actor actor, CancellationToken ct)
    {
        var teacher = actor.Id;
        var versions = db.CourseVersions.AsNoTracking().Where(v => v.AuthorId == teacher);
        var roster = await (from enrollment in db.Enrollments
                            join version in db.CourseVersions on enrollment.CourseVersionId equals version.Id
                            join account in db.AccountStates on enrollment.UserId equals account.UserId
                            where version.AuthorId == teacher && enrollment.Status != EnrollmentStatus.Withdrawn
                            orderby version.Title, account.DisplayName
                            select new
                            {
                                versionId = version.Id, courseTitle = version.Title,
                                learnerId = account.UserId, name = account.DisplayName,
                                status = enrollment.Status.ToString(),
                                completed = db.Sessions.Count(s => s.EnrollmentId == enrollment.Id &&
                                    s.Status == SessionStatus.Completed)
                            }).ToListAsync(ct);
        var assignments = await db.Set<AcademicAssignment>().AsNoTracking().Where(x => x.AuthorId == teacher)
            .OrderByDescending(x => x.DueAt).ToListAsync(ct);
        var learnerIds = assignments.Select(row => row.LearnerId).Distinct().ToArray();
        var sessions = await db.Set<AcademicSession>().AsNoTracking().Where(x => learnerIds.Contains(x.LearnerId))
            .ToListAsync(ct);
        var completedAssignments = assignments.Where(assignment => sessions.Any(session =>
            session.LearnerId == assignment.LearnerId && IsCompleted(session.Payload, assignment)))
            .Select(row => row.Id).ToArray();
        return new
        {
            roster, assignments, completedAssignments,
            canCreateCourses = actor.Has(Permissions.Create),
            courseCount = await versions.CountAsync(ct),
            publishedCourseCount = await versions.CountAsync(v => v.Status == PublicationStatus.Published &&
                db.Set<PublicationWindow>().Any(window => window.CourseVersionId == v.Id && window.EndedAt == null) &&
                !db.Set<CourseVersionAccessBlock>().Any(block => block.CourseVersionId == v.Id), ct)
        };
    }

    public async Task CreateAssignmentAsync(Guid teacher, AssignmentInput input, CancellationToken ct)
    {
        var title = input.Title?.Trim();
        var instructions = input.Instructions?.Trim();
        if (title?.Length is not (>= 1 and <= 120) || instructions?.Length is not (>= 1 and <= 1200) ||
            !catalog.Plan.Any(p => p.Id == input.ActivityId) || input.RequestId == Guid.Empty ||
            input.DueAt <= clock.GetUtcNow() || input.DueAt > clock.GetUtcNow().AddYears(1))
            throw AcademicStudy.Invalid("Điền tên, hướng dẫn, bài học và hạn giao hợp lệ.");
        if (!await (from version in db.CourseVersions
                    join enrollment in db.Enrollments on version.Id equals enrollment.CourseVersionId
                    where version.AuthorId == teacher && version.Id == input.CourseVersionId &&
                        enrollment.UserId == input.LearnerId && enrollment.Status == EnrollmentStatus.Active
                    select enrollment.Id).AnyAsync(ct))
            throw AcademicStudy.Missing();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var key = "EStudy:AcademicAssignment:" + input.RequestId.ToString("D");
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = {key}, @LockMode = N'Exclusive',
                @LockOwner = N'Transaction', @LockTimeout = 8000;
            IF @result < 0 THROW 51070, 'Academic assignment lock unavailable.', 1;
            """, ct);
        var existing = await db.Set<AcademicAssignment>().FindAsync([input.RequestId], ct);
        if (existing is not null)
        {
            if (existing.AuthorId == teacher && existing.LearnerId == input.LearnerId &&
                existing.CourseVersionId == input.CourseVersionId && existing.Title == title &&
                existing.Instructions == instructions && existing.ActivityId == input.ActivityId && existing.DueAt == input.DueAt)
                return;
            throw new UseCaseException(409, "academic.assignment_request_conflict", "Yêu cầu giao bài đã được sử dụng.");
        }
        db.Set<AcademicAssignment>().Add(new()
        {
            Id = input.RequestId, AuthorId = teacher, LearnerId = input.LearnerId, CourseVersionId = input.CourseVersionId,
            ActivityId = input.ActivityId, Title = title, Instructions = instructions,
            AssignedAt = clock.GetUtcNow(), DueAt = input.DueAt.ToUniversalTime()
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task<object> AssignmentsAsync(Guid learner, CancellationToken ct)
    {
        var rows = await (from row in db.Set<AcademicAssignment>().AsNoTracking()
                      join version in db.CourseVersions.AsNoTracking() on row.CourseVersionId equals version.Id
                      where row.LearnerId == learner && db.Enrollments.Any(e => e.UserId == learner &&
                          e.CourseVersionId == version.Id && e.Status != EnrollmentStatus.Withdrawn)
                      orderby row.DueAt
                      select new { Assignment = row, Course = version.Title })
            .ToListAsync(ct);
        var sessions = await db.Set<AcademicSession>().AsNoTracking().Where(session => session.LearnerId == learner)
            .Select(session => session.Payload).ToListAsync(ct);
        return rows.Select(item => new
        {
            item.Assignment.Id, item.Assignment.Title, item.Assignment.Instructions, item.Assignment.DueAt,
            item.Assignment.ActivityId, item.Course,
            completedOnTime = sessions.Any(payload => IsCompleted(payload, item.Assignment))
        });
    }

    public async Task<object> AdminDashboardAsync(CancellationToken ct)
    {
        var accounts = await (from state in db.AccountStates.AsNoTracking()
                              join user in db.Users.AsNoTracking() on state.UserId equals user.Id
                              orderby state.AccountKind, state.DisplayName
                              select new { id = user.Id, user.Email, name = state.DisplayName, kind = state.AccountKind,
                                  state.IsSuspended, revision = state.Rev,
                                  canCreateCourses = db.UserRoles.Any(link => link.UserId == user.Id &&
                                      db.Roles.Any(role => role.Id == link.RoleId && role.Name == AcademicBootstrap.CreatorRole)) })
            .ToListAsync(ct);
        var applications = await db.Set<TeacherApplication>().AsNoTracking()
            .OrderByDescending(a => a.SubmittedAt).Select(a => new
            {
                a.Id, name = a.Form.FullName, a.Form.Bio, a.Form.TeachingExperience, a.Form.Motivation,
                a.Form.QualificationSummary, status = a.Status.ToString(), revision = a.Rev, a.DecisionReason
            }).ToListAsync(ct);
        return new
        {
            accounts, applications,
            courses = await db.CourseVersions.CountAsync(ct),
            published = await db.CourseVersions.CountAsync(x => x.Status == PublicationStatus.Published &&
                !db.Set<CourseVersionAccessBlock>().Any(block => block.CourseVersionId == x.Id), ct),
            pending = await db.CourseVersions.CountAsync(x => x.Status == PublicationStatus.InReview, ct),
            enrollments = await db.Enrollments.CountAsync(ct),
            studySessions = await db.Set<AcademicSession>().CountAsync(ct),
            announcement = await AnnouncementAsync(ct)
        };
    }

    public async Task SuspendAsync(Actor admin, Guid id, SuspensionInput input, CancellationToken ct)
    {
        var state = await db.AccountStates.FindAsync([id], ct) ?? throw AcademicStudy.Missing();
        if (state.AccountKind == "Admin") throw AcademicStudy.Invalid("Tài khoản quản trị demo được bảo vệ.");
        var user = await users.FindByIdAsync(id.ToString()) ?? throw AcademicStudy.Missing();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        state.ChangeSuspension(admin.Id, input.Revision, input.Suspend, input.Reason, clock.GetUtcNow());
        AcademicBootstrap.Check(await users.UpdateSecurityStampAsync(user));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task SetTeacherRoleAsync(Guid id, RoleInput input, CancellationToken ct)
    {
        if (!input.CanCreateCourses.HasValue) throw AcademicStudy.Invalid("Chọn cấp hoặc thu quyền soạn khóa.");
        var state = await db.AccountStates.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == id, ct);
        if (state?.AccountKind != "Teacher") throw AcademicStudy.Missing();
        var user = await users.FindByIdAsync(id.ToString()) ?? throw AcademicStudy.Missing();
        var exists = await users.IsInRoleAsync(user, AcademicBootstrap.CreatorRole);
        if (exists == input.CanCreateCourses) return;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        AcademicBootstrap.Check(exists ? await users.RemoveFromRoleAsync(user, AcademicBootstrap.CreatorRole)
            : await users.AddToRoleAsync(user, AcademicBootstrap.CreatorRole));
        AcademicBootstrap.Check(await users.UpdateSecurityStampAsync(user));
        await transaction.CommitAsync(ct);
    }

    public async Task DecideAsync(Guid admin, Guid id, DecisionInput input, CancellationToken ct)
    {
        var application = await db.Set<TeacherApplication>().FindAsync([id], ct) ?? throw AcademicStudy.Missing();
        if (application.Status != TeacherApplicationStatus.Pending || application.Rev != input.Revision)
            throw new UseCaseException(409, "academic.application_changed", "Hồ sơ đã thay đổi. Hãy tải lại.");
        if (!input.Approve && (string.IsNullOrWhiteSpace(input.Reason) || input.Reason.Length > 1000))
            throw AcademicStudy.Invalid("Cần lý do từ chối.");
        if (input.Approve) application.Approve(admin, input.Revision, Guid.NewGuid(), clock.GetUtcNow());
        else application.Reject(admin, input.Revision, Guid.NewGuid(), input.Reason, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
    }

    public async Task<string> AnnouncementAsync(CancellationToken ct) =>
        await db.Set<AcademicSite>().AsNoTracking().Where(row => row.Id == 1)
            .Select(row => row.Announcement).SingleOrDefaultAsync(ct) ?? "";

    public async Task PublishAnnouncementAsync(AnnouncementInput input, CancellationToken ct)
    {
        var announcement = input.Announcement?.Trim();
        if (announcement is null || announcement.Length > 400) throw AcademicStudy.Invalid("Thông báo tối đa 400 ký tự.");
        var site = await db.Set<AcademicSite>().FindAsync([1], ct) ?? throw AcademicStudy.Missing();
        site.Announcement = announcement;
        await db.SaveChangesAsync(ct);
    }

    public sealed record CourseEdit(Guid Revision, string Action, string? Title, string? Summary,
        string? Objective, Guid? LessonId, Guid? BlockId, string? Prompt, string? Answer);

    public async Task EditDraftAsync(Actor teacher, Guid id, CourseEdit input, CancellationToken ct)
    {
        if (!teacher.Has(Permissions.Create)) throw new UseCaseException(403, "access.denied", "Thiếu quyền soạn khóa học.");
        var course = await courses.FindAsync(id, ct);
        if (course is null || course.AuthorId != teacher.Id) throw AcademicStudy.Missing();
        if (course.Revision != input.Revision || course.Status is not (PublicationStatus.Draft or PublicationStatus.ChangesRequested))
            throw new UseCaseException(409, "academic.course_changed", "Chỉ sửa bản nháp hiện tại. Hãy tải lại.");
        var revision = Guid.NewGuid();
        try
        {
            switch (input.Action)
            {
                case "edit-course":
                    course.EditDetails(input.Title ?? "", input.Summary, input.Objective, revision);
                    break;
                case "delete-course" when course.Status == PublicationStatus.Draft && course.ReviewRequests.Count == 0:
                    db.RemoveRange(course.Contributors);
                    db.RemoveRange(course.Lessons);
                    db.Remove(course);
                    break;
                case "delete-lesson" when input.LessonId is Guid lesson:
                    db.Remove(course.RemoveLesson(lesson, revision));
                    break;
                case "delete-exercise" when input.LessonId is Guid lesson && input.BlockId is Guid block:
                    db.Remove(course.RemoveExercise(lesson, block, revision));
                    break;
                case "edit-exercise" when input.LessonId is Guid lesson && input.BlockId is Guid block:
                    course.EditTypingExercise(lesson, block, input.Prompt ?? "", input.Answer ?? "", revision);
                    break;
                default:
                    throw AcademicStudy.Invalid("Không thể thực hiện thao tác này trên bản nháp.");
            }
        }
        catch (DomainException error) { throw new UseCaseException(400, error.Code, error.Message); }
        await db.SaveChangesAsync(ct);
    }

    private static bool IsCompleted(string payload, AcademicAssignment assignment)
    {
        using var json = System.Text.Json.JsonDocument.Parse(payload);
        var session = json.RootElement;
        if (session.GetProperty("status").GetString() != "Completed" ||
            session.GetProperty("activity").GetProperty("completionKey").GetString() != AcademicCatalog.StudyKey(assignment.ActivityId))
            return false;
        var completedAt = session.GetProperty("completedAt").GetDateTimeOffset();
        return completedAt >= assignment.AssignedAt && completedAt <= assignment.DueAt;
    }
}
