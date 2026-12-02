using System.ComponentModel.DataAnnotations;
using System.Net.Mail;
using EStudy.Application.Common;

namespace EStudy.Application.Identity;

public sealed record RegistrationInput(string? Email, string? Password, string? ConfirmPassword, string? DisplayName);
public sealed record LearnerRegistration(string Email, string Password, string? DisplayName);
public sealed record EmailConfirmation(Guid UserId, string Email, string Token);

public interface IRegistrationAccess
{
    Task<EmailConfirmation?> RegisterLearnerAsync(LearnerRegistration input, CancellationToken ct);
    Task<EmailConfirmation?> GetConfirmationAsync(string email, CancellationToken ct);
    Task<bool> ConfirmEmailAsync(Guid userId, string token, CancellationToken ct);
}

public interface IConfirmationDelivery
{
    Task SendAsync(EmailConfirmation confirmation, CancellationToken ct);
}

public sealed class RegistrationUseCases(IRegistrationAccess access, IConfirmationDelivery delivery)
{
    public async Task RegisterAsync(RegistrationInput input, CancellationToken ct)
    {
        var email = ValidateEmail(input.Email);
        var password = input.Password;
        // Match the Identity password policy: ASCII classes, non-alphanumeric required.
        if (password is null || password.Length is < 8 or > 128 ||
            !password.Any(c => c is >= 'A' and <= 'Z') ||
            !password.Any(c => c is >= 'a' and <= 'z') ||
            !password.Any(c => c is >= '0' and <= '9') ||
            !password.Any(c => !(c is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9')))
            throw new UseCaseException(400, "identity.invalid_password", "Use 8–128 characters, uppercase, lowercase, digit and special character.");
        if (!string.Equals(password, input.ConfirmPassword, StringComparison.Ordinal))
            throw new UseCaseException(400, "identity.password_mismatch", "Passwords do not match.");
        var name = input.DisplayName?.Trim();
        if (name is { Length: > 40 } || (name?.Any(char.IsControl) ?? false))
            throw new UseCaseException(400, "identity.invalid_display_name", "Display name must be at most 40 characters.");
        var result = await access.RegisterLearnerAsync(new(email, password, string.IsNullOrEmpty(name) ? null : name), ct);
        if (result is not null) await delivery.SendAsync(result, ct);
    }

    public async Task ResendAsync(string? email, CancellationToken ct)
    {
        var confirmation = await access.GetConfirmationAsync(ValidateEmail(email), ct);
        if (confirmation is not null) await delivery.SendAsync(confirmation, ct);
    }

    public async Task ConfirmAsync(Guid userId, string? token, CancellationToken ct)
    {
        if (userId == Guid.Empty || string.IsNullOrWhiteSpace(token) || token.Length > 4096 ||
            !await access.ConfirmEmailAsync(userId, token, ct))
            throw new UseCaseException(400, "identity.invalid_confirmation", "Confirmation link is invalid or expired. Request a new link.");
    }

    private static string ValidateEmail(string? value)
    {
        var email = value?.Trim();
        if (email is null || email.Length is < 1 or > 254 || email.Any(char.IsControl) ||
            !new EmailAddressAttribute().IsValid(email) || !MailAddress.TryCreate(email, out var address) ||
            !string.Equals(address.Address, email, StringComparison.Ordinal))
            throw new UseCaseException(400, "identity.invalid_email", "Provide a valid email address.");
        return email;
    }
}
