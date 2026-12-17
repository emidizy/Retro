using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Retro.Application.Retrospectives.Dtos;
using Retro.Application.Retrospectives.Interfaces;
using Retro.WebApi.RateLimiting;

namespace Retro.WebApi.Controllers;

[Route("api/invitations")]
[EnableRateLimiting(RateLimitPolicies.InvitationJoin)]
public sealed class InvitationsController(IRetrospectiveService retrospectiveService) : BaseController
{
    [AllowAnonymous]
    [HttpPost("{token}/join")]
    public async Task<IActionResult> Join(string token, [FromBody] JoinRetrospectiveRequest request, CancellationToken cancellationToken)
    {
        var result = await retrospectiveService.JoinByInvitationAsync(Caller, token, request, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }
}
