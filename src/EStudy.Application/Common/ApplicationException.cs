namespace EStudy.Application.Common;

public sealed class UseCaseException(int status, string code, string message) : Exception(message)
{
    public int Status { get; } = status;
    public string Code { get; } = code;
}
public interface IUnitOfWork { Task CommitAsync(CancellationToken ct); }