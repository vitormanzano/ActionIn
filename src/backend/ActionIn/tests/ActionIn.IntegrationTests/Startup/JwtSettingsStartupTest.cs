using ActionIn.IntegrationTests.Infrastructure;
using Microsoft.Extensions.Options;

namespace ActionIn.IntegrationTests.Startup;

public class JwtSettingsStartupTest
{
    private const string UnusedConnectionString = "Host=localhost;Database=unused";

    [Theory]
    [InlineData("")]
    [InlineData("short-key")]
    [InlineData("0123456789012345678901234567890")]
    public void Startup_InvalidJwtKey_StopsTheApplication(string key)
    {
        using var factory = new IntegrationTestWebAppFactory(UnusedConnectionString)
            .WithWebHostBuilder(builder => builder.UseSetting("Jwt:Key", key));

        var exception = Assert.Throws<OptionsValidationException>(() => factory.CreateClient());

        Assert.Contains("Key", exception.Message);
    }

    [Fact]
    public void Startup_ValidJwtKey_StartsTheApplication()
    {
        using var factory = new IntegrationTestWebAppFactory(UnusedConnectionString);

        var client = factory.CreateClient();

        Assert.NotNull(client);
    }
}
