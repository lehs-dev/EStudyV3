namespace EStudy.Application.Content;

public enum CourseReviewAction { Approve, Return, Publish }

public sealed record CourseReviewAudit(Guid ActorId, CourseReviewAction Action, Guid VersionId, Guid? ReviewRequestId,
    Guid ExpectedRevision, Guid Revision, DateTimeOffset OccurredAt);

public interface ICourseReviewAuditWriter
{
    void Add(CourseReviewAudit audit);
}
