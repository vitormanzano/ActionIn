using ActionIn.Authentication.Application.Commands.Login;
using ActionIn.Authentication.Application.Commands.Logout;
using ActionIn.Authentication.Application.Commands.Refresh;
using ActionIn.Authentication.Application.Commands.RegisterAccount;
using ActionIn.Authentication.Application.Dtos;
using ActionIn.Authentication.Domain.Errors;
using ActionIn.Core.Infrastructure.Mediatr;
using ActionIn.Core.Results;
using ActionIn.WebApp.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ActionIn.WebApp.Controllers;

[ApiController]
[Route("auth")]
public class AuthenticationController(IMediatrHandler sender, TimeProvider timeProvider) : ControllerBase
{
    private const string RefreshTokenCookieName = "refresh-token";
    private const string RefreshTokenCookiePath = "/api/v1/auth";

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterAccountDto accountDto, CancellationToken cancellationToken)
    {
        var command = new RegisterAccountCommand(accountDto.Username, accountDto.Email, accountDto.Password);

        var result = await sender.Send(command, cancellationToken);

        return result.ToActionResult(this, () => Created());
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Login([FromBody] LoginAccountDto loginAccountDto, CancellationToken ct = default)
    {
        var command = new LoginCommand(loginAccountDto.Email, loginAccountDto.Password);

        var result = await sender.Send(command, ct);

        return result.ToActionResult(this, () =>
        {
            Response.Cookies.Append(RefreshTokenCookieName, result.Value.RefreshToken, RefreshTokenCookie(result.Value.RefreshTokenExpiresAt));
            return Ok(LoginResponseDto.From(result.Value.AccessToken, timeProvider.GetUtcNow()));
        });
    }

    [HttpPost("refresh")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh(CancellationToken ct = default)
    {
        string? presented = Request.Cookies[RefreshTokenCookieName];

        if (presented is null)
            return Result.Failure(AuthenticationErrors.RefreshToken.Missing).ToActionResult(this);

        var command = new RefreshCommand(presented);

        var result = await sender.Send(command, ct);

        if (result.IsFailure)
            Response.Cookies.Delete(RefreshTokenCookieName, RefreshTokenCookie());

        return result.ToActionResult(this, () =>
        {
            Response.Cookies.Append(RefreshTokenCookieName, result.Value.RefreshToken, RefreshTokenCookie(result.Value.RefreshTokenExpiresAt));
            return Ok(RefreshResponseDto.From(result.Value.AccessToken, timeProvider.GetUtcNow()));
        });
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout()
    {
        string? presented = Request.Cookies[RefreshTokenCookieName];

        if (presented is null)
            return Result.Failure(AuthenticationErrors.RefreshToken.Missing).ToActionResult(this);

        // Logout clears the cookie on every outcome from here on, failures included (ADR 0012). The callback
        // runs when the response starts, so it also reaches a 500: UseExceptionHandler clears the headers the
        // action already wrote, but keeps the OnStarting callbacks.
        Response.OnStarting(() =>
        {
            // Delete reuses the path and the flags of the cookie and sets its expiry in the past.
            Response.Cookies.Delete(RefreshTokenCookieName, RefreshTokenCookie());
            return Task.CompletedTask;
        });

        var command = new LogoutCommand(presented);

        // The user asked to leave, a closed tab must not cancel the revocation
        var result = await sender.Send(command, CancellationToken.None);

        return result.ToActionResult(this, () => NoContent());
    }

    /// <summary>
    /// The single source of the refresh token cookie options. The browser identifies a cookie by name,
    /// domain and path, so creating and deleting it must use the same options.
    /// </summary>
    private static CookieOptions RefreshTokenCookie(DateTimeOffset? expiresAt = null)
    {
        return new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            Path = RefreshTokenCookiePath,
            Secure = true,
            Expires = expiresAt,
        };
    }
}
