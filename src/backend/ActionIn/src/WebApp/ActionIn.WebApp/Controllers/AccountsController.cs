using ActionIn.Authentication.Application.Commands.EditAccount;
using ActionIn.Authentication.Application.Dtos;
using ActionIn.Core.Infrastructure.Mediatr;
using ActionIn.WebApp.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace ActionIn.WebApp.Controllers;

[ApiController]
[Route("accounts")]
public class AccountsController(IMediatrHandler sender) : ControllerBase
{
    [HttpPatch("me")]
    public async Task<IActionResult> Edit([FromBody] EditAccountDto accountDto, CancellationToken ct = default)
    {
        var command = new EditAccountCommand(User.GetUserId(), accountDto.CurrentPassword, accountDto.Username, accountDto.NewPassword);

        var result = await sender.Send(command, ct);

        return result.ToActionResult(this, () => NoContent());
    }
}
