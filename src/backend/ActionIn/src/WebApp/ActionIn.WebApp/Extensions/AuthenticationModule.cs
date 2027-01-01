using System.Reflection;
using ActionIn.Authentication.AntiCorruption;
using ActionIn.Authentication.AntiCorruption.Jwt;
using ActionIn.Authentication.Application.Commands.RegisterAccount;
using ActionIn.Authentication.Application.Notifications;
using ActionIn.Authentication.Application.Token;
using ActionIn.Authentication.Data;
using ActionIn.Authentication.Data.Repository;
using ActionIn.Authentication.Domain.Hasher;
using ActionIn.Authentication.Domain.Repository;
using ActionIn.Authentication.Domain.Services;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ActionIn.WebApp.Extensions;

public static class AuthenticationModule
{
    public static readonly Assembly ApplicationAssembly = typeof(RegisterAccountCommandHandler).Assembly;

    public static IServiceCollection AddAuthenticationModule(this IServiceCollection services, string connectionString, IConfiguration configuration)
    {
        services.AddCustomServices();
        services.AddDbCtx(connectionString);
        services.AddValidatorsFromAssembly(ApplicationAssembly);
        services.AddSmtp(configuration);
        services.AddTokenProvider();
        services.AddRefreshToken(configuration);

        return services;
    }

    private static IServiceCollection AddCustomServices(this IServiceCollection services)
    {
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IAccountUniquenessPolicy, AccountUniquenessPolicy>();
        services.AddScoped<IRefreshTokenRotationService, RefreshTokenRotationService>();
        services.AddScoped<IRefreshTokenRevocationService, RefreshTokenRevocationService>();

        services.AddScoped<IAuthenticationRepository, AuthenticationRepository>();
        services.AddScoped<IAccountUniquenessChecker, AuthenticationRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();

        return services;
    }

    private static IServiceCollection AddDbCtx(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AuthenticationContext>(options =>
            options.UseNpgsql(
                connectionString,
                x
                    => x.MigrationsHistoryTable("__EFMigrationsHistory", AuthenticationContext.Schema)));

        services.AddHealthChecks()
            .AddDbContextCheck<AuthenticationContext>(
                name: "postgres",
                tags: ["ready"]
            );

        return services;
    }


    private static IServiceCollection AddSmtp(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<SmtpSettings>()
            .Bind(configuration.GetSection(SmtpSettings.SectionName))
            .ValidateDataAnnotations()
            .Validate(settings => string.IsNullOrEmpty(settings.Username) == string.IsNullOrEmpty(settings.Password),
                "Smtp:Username and Smtp:Password must be set together.")
            .ValidateOnStart();

        services.AddScoped<IEmailSender, EmailSender>();

        return services;
    }

    private static IServiceCollection AddTokenProvider(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ITokenProvider, JwtTokenProvider>();

        return services;
    }

    private static IServiceCollection AddRefreshToken(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RefreshTokenSettings>()
            .Bind(configuration.GetSection(RefreshTokenSettings.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }
}



