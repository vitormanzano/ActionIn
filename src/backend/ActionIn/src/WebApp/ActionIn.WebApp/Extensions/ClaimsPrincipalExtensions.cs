using System.Security.Claims;
using ActionIn.Core.DomainObjects;
using Microsoft.IdentityModel.JsonWebTokens;

namespace ActionIn.WebApp.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static UserId GetUserId(this ClaimsPrincipal user)
    {
        var subject = user.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

        if (!UserId.TryParse(subject, out var userId))
        {
            throw new InvalidOperationException(
                "The authenticated user has no valid 'sub' claim. Is the endpoint missing authorization?");
        }

        return userId;
    }
}


