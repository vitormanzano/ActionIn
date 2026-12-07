using ActionIn.Authentication.Application.Token;

namespace ActionIn.Authentication.Tests.UnitTests.Token;

public class AccessTokenTests
{
    private const string TokenValue = "header.payload.signature";
    private static readonly DateTimeOffset ExpiresAt = new(2026, 12, 7, 14, 5, 0, TimeSpan.Zero);

    [Fact]
    public void Create_ValidArguments_KeepsTheValues()
    {
        var token = AccessToken.Create(TokenValue, ExpiresAt);

        Assert.Equal(TokenValue, token.Value);
        Assert.Equal(ExpiresAt, token.ExpiresAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyValue_Throws(string? value)
    {
        var exception = Assert.Throws<ArgumentException>(() => AccessToken.Create(value!, ExpiresAt));

        Assert.Equal("value", exception.ParamName);
    }

    [Fact]
    public void Create_DefaultExpiration_Throws()
    {
        var exception = Assert.Throws<ArgumentException>(() => AccessToken.Create(TokenValue, default));

        Assert.Equal("expiresAt", exception.ParamName);
    }

    [Fact]
    public void Create_NonUtcExpiration_StoresTheSameInstantInUtc()
    {
        var saoPauloTime = new DateTimeOffset(2026, 12, 7, 11, 5, 0, TimeSpan.FromHours(-3));

        var token = AccessToken.Create(TokenValue, saoPauloTime);

        Assert.Equal(TimeSpan.Zero, token.ExpiresAt.Offset);
        Assert.Equal(saoPauloTime, token.ExpiresAt);
        Assert.True(token.ExpiresAt.EqualsExact(ExpiresAt));
    }

    [Fact]
    public void ToString_DoesNotExposeTheTokenValue()
    {
        var token = AccessToken.Create(TokenValue, ExpiresAt);

        var text = token.ToString();

        Assert.DoesNotContain(TokenValue, text);
        Assert.Contains("2026-12-07T14:05:00.0000000+00:00", text);
    }

    [Fact]
    public void Equals_SameValueAndInstant_ReturnsTrue()
    {
        var first = AccessToken.Create(TokenValue, ExpiresAt);
        var second = AccessToken.Create(TokenValue, ExpiresAt);

        Assert.Equal(first, second);
    }
}


