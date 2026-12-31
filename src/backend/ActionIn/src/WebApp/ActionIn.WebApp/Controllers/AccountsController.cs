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
    public async Task<IActionResult> Edit([FromBody] EditAccountDto accountDto)
    {
        var command = new EditAccountCommand(User.GetUserId(), accountDto.CurrentPassword, accountDto.Username, accountDto.NewPassword);

        // A new password ends every session, a closed tab must not cancel the revocation
        var result = await sender.Send(command, CancellationToken.None);

        return result.ToActionResult(this, () => NoContent());
    }
}
