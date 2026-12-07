using ActionIn.Authentication.Application.Token;
using ActionIn.Core.DomainObjects;
using ActionIn.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace ActionIn.IntegrationTests.Authentication.Token;

public class JwtTokenRoundTripTest : IDisposable
{
    private const string UnusedConnectionString = "Host=localhost;Database=unused";

    private readonly IntegrationTestWebAppFactory _factory = new(UnusedConnectionString);

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task IssuedToken_IsAcceptedByTheBearerValidation()
    {
        using var scope = _factory.Services.CreateScope();
        var tokenProvider = scope.ServiceProvider.GetRequiredService<ITokenProvider>();
        var bearerOptions = scope.ServiceProvider
            .GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme);
        var userId = UserId.Create(Guid.NewGuid());

        var token = tokenProvider.GenerateAccessToken(userId);

        var result = await new JsonWebTokenHandler()
            .ValidateTokenAsync(token.Value, bearerOptions.TokenValidationParameters);

        Assert.True(result.IsValid, result.Exception?.Message);
        Assert.Equal(userId.ToString(), result.Claims[JwtRegisteredClaimNames.Sub]);
    }
}
