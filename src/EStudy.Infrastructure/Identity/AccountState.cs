namespace EStudy.Infrastructure.Identity;

// Identity persistence metadata. Account kind is never accepted from public registration.
public sealed class AccountState
{
    private AccountState() { }
    internal static AccountState NewLearner(Guid userId, string? displayName, DateTimeOffset now) =>
        new()
        {
            UserId = userId,
            DisplayName = displayName,
            AccountKind = "Learner",
            ActivationState = "Active",
            ActivatedAt = now,
            UpdatedAt = now,
            Rev = Guid.NewGuid()
        };

    public Guid UserId { get; private set; }
    public string? DisplayName { get; private set; }
    public string AccountKind { get; private set; } = null!;
    public string ActivationState { get; private set; } = null!;
    public DateTimeOffset? ActivatedAt { get; private set; }
    public bool IsSuspended { get; private set; }
    public DateTimeOffset? SuspendedAt { get; private set; }
    public Guid? SuspendedBy { get; private set; }
    public string? Reason { get; private set; }
    public Guid Rev { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
}
