using EStudy.Application.Learning;

internal static class TeacherGuidanceEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        var publicGroup = api.MapGroup("/catalog/teachers");
        NoStore(publicGroup);
        publicGroup.MapGet("/{id:guid}/offerings", (Guid id, int? page, TeacherGuidanceUseCases service, CancellationToken ct) =>
            service.PublicOfferingsAsync(id, page ?? 1, ct));
        var teacher = api.MapGroup("/teacher/guidance").RequireAuthorization();
        NoStore(teacher);
        teacher.MapGet("/offerings", (int? page, TeacherGuidanceUseCases service, CancellationToken ct) => service.OwnOfferingsAsync(page ?? 1, ct));
        teacher.MapPost("/offerings", (OfferingInput input, TeacherGuidanceUseCases service, CancellationToken ct) => service.SaveOfferingAsync(null, input, ct));
        teacher.MapPost("/offerings/{id:guid}", (Guid id, OfferingInput input, TeacherGuidanceUseCases service, CancellationToken ct) => service.SaveOfferingAsync(id, input, ct));
        teacher.MapGet("/relationships", (int? page, TeacherGuidanceUseCases service, CancellationToken ct) => service.TeacherRelationshipsAsync(page ?? 1, ct));
        teacher.MapGet("/relationships/{id:guid}/progress", (Guid id, int? page, TeacherGuidanceUseCases service, CancellationToken ct) => service.TeacherProgressAsync(id, page ?? 1, ct));
        teacher.MapPost("/relationships/{id:guid}/end", (Guid id, GuidedEndInput input, TeacherGuidanceUseCases service, CancellationToken ct) => service.EndAsync(id, input, true, ct));
        var learner = api.MapGroup("/guided").RequireAuthorization();
        NoStore(learner);
        learner.MapPost("/offerings/{id:guid}/join", (Guid id, GuidedJoinInput input, TeacherGuidanceUseCases service, CancellationToken ct) => service.JoinAsync(id, input, ct));
        learner.MapGet("/relationships", (int? page, TeacherGuidanceUseCases service, CancellationToken ct) => service.LearnerRelationshipsAsync(page ?? 1, ct));
        learner.MapPost("/relationships/{id:guid}/end", (Guid id, GuidedEndInput input, TeacherGuidanceUseCases service, CancellationToken ct) => service.EndAsync(id, input, false, ct));
    }
    private static void NoStore(RouteGroupBuilder group) => group.AddEndpointFilter(async (context, next) =>
    {
        context.HttpContext.Response.Headers.CacheControl = "no-store";
        return await next(context);
    });
}
