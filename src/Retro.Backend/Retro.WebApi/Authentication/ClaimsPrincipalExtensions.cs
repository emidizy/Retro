using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Retro.Application.Common;
using Retro.Application.Identity.Options;

namespace Retro.WebApi.Authentication;

public static class ClaimsPrincipalExtensions
{
    public static CallerContext ToCallerContext(this ClaimsPrincipal? principal)
    {
        if (principal is null)
        {
            return CallerContext.Anonymous;
        }

        var userId = ReadGuid(principal, ClaimTypes.NameIdentifier)
                     ?? ReadGuid(principal, JwtRegisteredClaimNames.Sub);
        var participantId = ReadGuid(principal, RetroClaimTypes.ParticipantId);
        var retrospectiveId = ReadGuid(principal, RetroClaimTypes.RetrospectiveId);
        return new CallerContext(userId, participantId, retrospectiveId);
    }

    private static Guid? ReadGuid(ClaimsPrincipal principal, string claimType)
        => Guid.TryParse(principal.FindFirst(claimType)?.Value, out var value) ? value : null;
}
