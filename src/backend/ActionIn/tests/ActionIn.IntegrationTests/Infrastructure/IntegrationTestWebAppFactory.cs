using ActionIn.Authentication.Application.Notifications;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace ActionIn.IntegrationTests.Infrastructure;

public sealed class IntegrationTestWebAppFactory(string connectionString) : WebApplicationFactory<Program>
{
    public const string JwtKey = "integration-tests-signing-key-0123456789";
    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);
    public FakeEmailSender EmailSender { get; } = new();
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Test");
        builder.UseSetting("ConnectionStrings:DefaultConnection", connectionString);
        builder.UseSetting("Jwt:Key", JwtKey);

        builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IEmailSender>();
                services.AddSingleton<IEmailSender>(EmailSender);

                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(Clock);
            });
    }
}


