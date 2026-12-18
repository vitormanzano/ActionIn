using ActionIn.Authentication.Application.Commands.Login;
using ActionIn.Authentication.Application.Commands.Refresh;
using ActionIn.Authentication.Application.Commands.RegisterAccount;
using ActionIn.Authentication.Application.Dtos;
using ActionIn.Core.Infrastructure.Mediatr;
using ActionIn.WebApp.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ActionIn.WebApp.Controllers;

[ApiController]
[Route("auth")]
public class AuthenticationController(IMediatrHandler sender, TimeProvider timeProvider) : ControllerBase
{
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
            Response.Cookies.Append("refresh-token", result.Value.RefreshToken, TokenCookie(result.Value.RefreshTokenExpiresAt));
            return Ok(LoginResponseDto.From(result.Value.AccessToken, timeProvider.GetUtcNow()));
        });
    }

    [HttpPost("refresh")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh(CancellationToken ct = default)
    {
        string? presented = Request.Cookies["refresh-token"];

        if (presented is null)
            return Unauthorized("Refresh token cookie expected.");

        var command = new RefreshCommand(presented);

        var result = await sender.Send(command, ct);

        return result.ToActionResult(this, () =>
        {
            Response.Cookies.Append("refresh-token", result.Value.RefreshToken, TokenCookie(result.Value.RefreshTokenExpiresAt));
            return Ok(RefreshResponseDto.From(result.Value.AccessToken, timeProvider.GetUtcNow()));
        });
    }

    private static CookieOptions TokenCookie(DateTimeOffset expiresAt)
    {
        return new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            Path = "/api/v1/auth",
            Secure = true,
            Expires = expiresAt,
        };
    }
}
