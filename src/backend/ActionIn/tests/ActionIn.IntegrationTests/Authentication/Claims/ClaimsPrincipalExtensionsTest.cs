using System.Security.Claims;
using ActionIn.WebApp.Extensions;
using Microsoft.IdentityModel.JsonWebTokens;

namespace ActionIn.IntegrationTests.Authentication.Claims;

public class ClaimsPrincipalExtensionsTest
{
    private static ClaimsPrincipal CreateUser(params Claim[] claims)
        => new(new ClaimsIdentity(claims, authenticationType: "Test"));

    [Fact]
    public void GetUserId_ValidSubClaim_ReturnsTheUserId()
    {
        var guid = Guid.NewGuid();
        var user = CreateUser(new Claim(JwtRegisteredClaimNames.Sub, guid.ToString()));

        var userId = user.GetUserId();

        Assert.Equal(guid, userId.Value);
    }

    [Fact]
    public void GetUserId_MissingSubClaim_Throws()
    {
        var user = CreateUser();

        Assert.Throws<InvalidOperationException>(() => user.GetUserId());
    }

    [Theory]
    [InlineData("not-a-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public void GetUserId_InvalidSubClaim_Throws(string subject)
    {
        var user = CreateUser(new Claim(JwtRegisteredClaimNames.Sub, subject));

        Assert.Throws<InvalidOperationException>(() => user.GetUserId());
    }

    [Fact]
    public void GetUserId_OnlyNameIdentifierClaim_Throws()
    {
        var user = CreateUser(new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()));

        Assert.Throws<InvalidOperationException>(() => user.GetUserId());
    }
}
