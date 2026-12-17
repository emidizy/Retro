using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Retro.Application.Dtos.Retrospectives;
using Retro.Application.Retrospectives;

namespace Retro.WebApi.Controllers;

[Route("api/invitations")]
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
