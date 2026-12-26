using ActionIn.Core.Messages.Commands;

namespace ActionIn.Authentication.Application.Commands.Refresh;

public sealed record RefreshCommand(string RefreshToken) : Command<RefreshResult>
{
    public override string ToString() => "RefreshCommand {{ RefreshToken = [redacted] }}";
}
