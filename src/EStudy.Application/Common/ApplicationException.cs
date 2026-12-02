namespace EStudy.Application.Common;

public sealed class UseCaseException(int status, string code, string message) : Exception(message)
{
    public int Status { get; } = status;
    public string Code { get; } = code;
}
public interface IUnitOfWork
{
    Task CommitAsync(CancellationToken ct);
    // Reorder commit: persists section/lesson positions without tripping the
    // per-version/per-section unique Position index mid-write. The store
    // first shifts the version's positions out of the way in one statement,
    // then saves the new order — all inside one transaction.
    Task CommitReorderAsync(Guid courseId, CancellationToken ct);
}
