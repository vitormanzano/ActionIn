using ActionIn.Core.Messages.Commands;

namespace ActionIn.Authentication.Application.Commands.Logout;

public sealed record LogoutCommand(string RefreshToken) : Command
{
    public override string ToString() => "LogoutCommand {{ RefreshToken = [redacted] }}";

}


