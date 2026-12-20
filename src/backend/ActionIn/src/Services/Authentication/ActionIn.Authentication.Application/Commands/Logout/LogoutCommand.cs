using ActionIn.Core.DomainObjects;
using ActionIn.Core.Messages.Commands;

namespace ActionIn.Authentication.Application.Commands.Logout;

public sealed record LogoutCommand(string RefreshToken, UserId AccountId) : Command
{
}


