using EStudy.Application.Identity;
using EStudy.Application.Retention;

namespace EStudy.Application.Learning;

public sealed record OpenLearningSessionDto(Guid SessionId, string LessonTitle, string Status);

public sealed record LearnerHomeDto(Guid AccountId, OpenLearningSessionDto? OpenSession, int DueVocabularyCount,
    PathSelectionDto? PathSelection, IReadOnlyList<ProgressEnrollmentDto> RecentEnrollments);

public interface ILearnerHomeQueries
{
    Task<OpenLearningSessionDto?> LatestOpenSessionAsync(Guid learnerId, CancellationToken ct);
}

public sealed class LearnerHomeUseCases(ILearnerHomeQueries home, IProgressQueries progress, IReviewQueries review,
    ICurriculumQueries curricula, LearnerOnboarding onboarding, TimeProvider clock)
{
    public async Task<LearnerHomeDto> GetAsync(Actor actor, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        var now = clock.GetUtcNow();
        var open = await home.LatestOpenSessionAsync(actor.Id, ct);
        var due = await review.DueAsync(actor.Id, now, 1, 1, ct);
        var path = await curricula.ActiveSelectionAsync(actor.Id, ct);
        var recent = await progress.EnrollmentsAsync(actor.Id, 0, 3, ct);
        return new LearnerHomeDto(actor.Id, open, due.Total, path, recent);
    }
}
