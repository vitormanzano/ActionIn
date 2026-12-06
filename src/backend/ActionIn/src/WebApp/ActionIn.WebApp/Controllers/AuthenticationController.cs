using ActionIn.Authentication.Application.Commands.RegisterAccount;
using ActionIn.Authentication.Application.Dtos;
using ActionIn.Core.Infrastructure.Mediatr;
using ActionIn.WebApp.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ActionIn.WebApp.Controllers;

[ApiController]
[Route("auth")]
public class AuthenticationController(IMediatrHandler sender) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterAccountDto accountDto, CancellationToken cancellationToken)
    {
        var command = new RegisterAccountCommand(accountDto.Username, accountDto.Email, accountDto.Password);

        var result = await sender.Send(command, cancellationToken);

        return result.ToActionResult(this, () => Created());
    }
}


