using System.Reflection;
using System.Text;
using ActionIn.Authentication.AntiCorruption.Jwt;
using ActionIn.Core.Infrastructure.Behaviors;
using ActionIn.Core.Infrastructure.Interceptor;
using ActionIn.Core.Infrastructure.Mediatr;
using ActionIn.WebApp.Settings;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Net.Http.Headers;

namespace ActionIn.WebApp.Extensions;

public static class ServiceExtensions
{
    public static IServiceCollection AddDbInterceptor(this IServiceCollection services)
    {
        services.AddScoped<PublishDomainEventInterceptor>();

        return services;
    }

    public static IServiceCollection Mediator(this IServiceCollection services, string? licenseKey, params Assembly[] moduleAssemblies)
    {
        services.AddScoped<IMediatrHandler, MediatrHandler>();

        services.AddMediatR(cfg =>
            {
                cfg.LicenseKey = licenseKey;
                cfg.RegisterServicesFromAssemblies(moduleAssemblies);

                cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
                cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
            });

        return services;
    }

    public static IServiceCollection HealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddCheck<SampleHealthCheck>(
                "Sample health check",
                failureStatus: HealthStatus.Unhealthy,
                tags: new[] { "sample" });

        return services;
    }

    public static IServiceCollection AddCorsPolicy(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<CorsSettings>()
            .Bind(configuration.GetSection(CorsSettings.SectionName))
            .ValidateDataAnnotations()
            .Validate(settings => settings.AllowedOrigins.All(IsValidOrigin),
                "Cors:AllowedOrigins must contain only scheme://host[:port], without path or trailing slash.")
            .ValidateOnStart();

        services.AddCors();

        services.AddOptions<CorsOptions>()
            .Configure<IOptions<CorsSettings>>((cors, settings) =>
                cors.AddPolicy(CorsSettings.PolicyName, policy => policy
                    .WithOrigins(settings.Value.AllowedOrigins)
                    .WithMethods(HttpMethods.Get, HttpMethods.Post, HttpMethods.Put, HttpMethods.Patch, HttpMethods.Delete)
                    .WithHeaders(HeaderNames.Authorization, HeaderNames.ContentType)
                    .SetPreflightMaxAge(TimeSpan.FromMinutes(10))));

        return services;
    }

    public static IServiceCollection AddJwt(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtSettings>()
            .Bind(configuration.GetSection(JwtSettings.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtSettings>>((options, settings) =>
            {
                var jwt = settings.Value;

                options.MapInboundClaims = false;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
            });

        return services;
    }

    private static bool IsValidOrigin(string origin) =>
        Uri.TryCreate(origin, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
        && uri.AbsolutePath == "/"
        && !origin.EndsWith('/');
}


