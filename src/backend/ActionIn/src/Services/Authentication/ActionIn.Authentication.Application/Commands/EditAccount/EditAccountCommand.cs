using ActionIn.Core.DomainObjects;
using ActionIn.Core.Messages.Commands;

namespace ActionIn.Authentication.Application.Commands.EditAccount;

public sealed record EditAccountCommand(UserId UserId,
    string? CurrentPassword,
    string? Username,
    string? NewPassword) : Command
{
    public override string ToString() =>
        "UserId = [Redacted] | CurrentPassword = [Redacted] " +
         $"Username = {Username} | NewPassword = [Redacted]";
}
