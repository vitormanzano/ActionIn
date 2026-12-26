using Microsoft.Net.Http.Headers;

namespace ActionIn.IntegrationTests.Infrastructure;

public static class RefreshTokenCookieHelper
{
    private const string RefreshCookiePath = "/api/v1/auth";
    private const string RefreshCookieName = "refresh-token";
    public static void AssertRefreshTokenCookieCleared(HttpResponseMessage response)
    {
        SetCookieHeaderValue cookie = ReadSingleRefreshTokenCookie(response);

        Assert.Equal(RefreshCookieName, cookie.Name.ToString());
        Assert.Empty(cookie.Value.ToString());

        // The browser replaces a cookie only when name, domain and path match the ones it was set with.
        Assert.Equal(RefreshCookiePath, cookie.Path.Value);
        Assert.NotNull(cookie.Expires);
        Assert.True(cookie.Expires < DateTimeOffset.UtcNow, "The cookie must expire in the past for the browser to drop it.");

        Assert.True(cookie.HttpOnly);
        Assert.True(cookie.Secure);
        Assert.Equal(SameSiteMode.Strict, cookie.SameSite);
    }

    /// <summary>
    /// Returns the only Set-Cookie for the refresh token in the response.
    /// RFC 6265 §4.1.1: servers SHOULD NOT include more than one Set-Cookie header field
    /// in the same response with the same cookie-name.
    /// </summary>
    public static SetCookieHeaderValue ReadSingleRefreshTokenCookie(HttpResponseMessage response)
    {
        Assert.True(response.Headers.TryGetValues(HeaderNames.SetCookie, out var setCookies));

        IList<SetCookieHeaderValue> cookies = SetCookieHeaderValue.ParseList(setCookies.ToList());

        return Assert.Single(cookies, cookie => cookie.Name.Equals(RefreshCookieName, StringComparison.Ordinal));
    }
}


