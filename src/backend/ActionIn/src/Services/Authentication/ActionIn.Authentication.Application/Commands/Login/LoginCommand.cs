using ActionIn.Core.Messages.Commands;

namespace ActionIn.Authentication.Application.Commands.Login;

public sealed record LoginCommand(string Email, string Password) : Command<LoginResult>
{
    public override string ToString() => "LoginCommand{{ {email}, {password} }}";

}
