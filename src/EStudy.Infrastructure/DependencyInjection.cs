using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        // Placeholder allows EF design-time model creation; real DB commands require explicit configuration.
        var connection = config.GetConnectionString("StudyDb") ?? throw new InvalidOperationException("Configure ConnectionStrings:StudyDb.");
        services.AddDbContext<StudyDbContext>(o => o.UseSqlServer(connection));
        services.AddIdentity<IdentityUser<Guid>, IdentityRole<Guid>>(o =>
        {
            o.User.RequireUniqueEmail = true;
            o.Password.RequiredLength = 8;
            o.Password.RequireUppercase = true;
            o.Password.RequireLowercase = true;
            o.Password.RequireDigit = true;
            o.Password.RequireNonAlphanumeric = true;
            o.Lockout.MaxFailedAccessAttempts = 5;
            o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            // Teacher username activation is a later use case; current email accounts must confirm.
            o.SignIn.RequireConfirmedEmail = true;
        }).AddEntityFrameworkStores<StudyDbContext>().AddDefaultTokenProviders();
        services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(24));
        services.AddScoped<IRegistrationAccess, RegistrationAccess>();
        services.AddScoped<IConfirmationDelivery, SmtpConfirmationDelivery>();
        services.AddScoped<RegistrationUseCases>();
        services.AddScoped<IIdentityAccess, IdentityAccess>();
        services.AddScoped<CourseStore>();
        services.AddScoped<ICourseRepository>(s => s.GetRequiredService<CourseStore>());
        services.AddScoped<ICourseQueries>(s => s.GetRequiredService<CourseStore>());
        services.AddScoped<IUnitOfWork>(s => s.GetRequiredService<CourseStore>());
        services.AddScoped<CourseUseCases>();
        services.AddSingleton(TimeProvider.System);
        return services;
    }
}