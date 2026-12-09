using EStudy.Application.Common;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed class AcademicAccounts(StudyDbContext db, UserManager<IdentityUser<Guid>> users,
    SignInManager<IdentityUser<Guid>> signIn, TimeProvider clock)
{
    public sealed record Registration(string? Name, string? Email, string? Password, string? ConfirmPassword);
    public sealed record Credentials(string? Email, string? Password, string? Portal);

    public async Task RegisterAsync(Registration input, CancellationToken ct)
    {
        var name = input.Name?.Trim();
        var email = input.Email?.Trim().ToLowerInvariant();
        if (name is not { Length: >= 2 and <= 40 } || name.Any(char.IsControl) ||
            email is not { Length: > 0 and <= 254 } || !email.EndsWith("@estudy.test", StringComparison.Ordinal) ||
            input.Password is not { Length: >= 8 and <= 128 } password || input.ConfirmPassword != password)
            throw AcademicStudy.Invalid("Nhập tên, email giả @estudy.test và mật khẩu xác nhận khớp nhau.");
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var user = new IdentityUser<Guid>
        {
            Id = Guid.NewGuid(), UserName = email, Email = email, EmailConfirmed = true, LockoutEnabled = true
        };
        AcademicBootstrap.Check(await users.CreateAsync(user, password));
        db.AccountStates.Add(AccountState.NewLearner(user.Id, name, clock.GetUtcNow()));
        db.Set<AcademicLearner>().Add(AcademicStudy.NewLearner(user.Id, name, false));
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task LoginAsync(Credentials input, CancellationToken ct)
    {
        if (input.Email is not { Length: > 0 and <= 254 } || input.Password is not { Length: > 0 and <= 128 })
            throw InvalidLogin();
        var user = await users.FindByEmailAsync(input.Email.Trim());
        if (user is null) throw InvalidLogin();
        var state = await db.AccountStates.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == user.Id, ct);
        if (state is null || state.IsSuspended || state.ActivationState != "Active" ||
            (input.Portal == "admin") != (state.AccountKind == "Admin"))
            throw InvalidLogin();
        if (!(await signIn.PasswordSignInAsync(user, input.Password, isPersistent: false, lockoutOnFailure: true)).Succeeded)
            throw InvalidLogin();
    }

    public async Task<object> AccountAsync(Guid id, CancellationToken ct)
    {
        return await (from user in db.Users.AsNoTracking()
                      join state in db.AccountStates.AsNoTracking() on user.Id equals state.UserId
                      where user.Id == id
                      select new { id, user.Email, name = state.DisplayName, kind = state.AccountKind })
            .SingleOrDefaultAsync(ct) ?? throw InvalidLogin();
    }

    public sealed record DisplayNameInput(string Name);

    public async Task RenameAsync(Guid id, DisplayNameInput input, CancellationToken ct)
    {
        var name = input.Name?.Trim();
        if (name is not { Length: >= 2 and <= 40 } || name.Any(char.IsControl))
            throw AcademicStudy.Invalid("Tên hiển thị phải có từ 2 đến 40 ký tự.");
        var state = await db.AccountStates.FindAsync([id], ct) ?? throw InvalidLogin();
        state.ChangeAcademicDisplayName(name, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
    }

    private static UseCaseException InvalidLogin() =>
        new(401, "academic.invalid_credentials", "Email, mật khẩu hoặc cổng đăng nhập chưa đúng.");
}
