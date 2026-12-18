using Microsoft.AspNetCore.Mvc;
using Retro.Application.Common;
using Retro.Application.Workspaces.Dtos;
using Retro.Application.Workspaces.Interfaces;

namespace Retro.WebApi.Controllers;

[Route("api/workspace-invitations")]
public sealed class WorkspaceInvitationsController(IWorkspaceInvitationService invitationService) : BaseController
{
    [HttpGet("{token}")]
    public async Task<IActionResult> GetInvitation(string token, CancellationToken cancellationToken)
    {
        if (Caller.UserId is not Guid userId)
        {
            return Failure(Result<WorkspaceInvitationPreviewDto>.Failure("Authentication required.", ResultError.Unauthorized));
        }

        var result = await invitationService.GetPreviewAsync(userId, token, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost("{token}/accept")]
    public async Task<IActionResult> AcceptInvitation(string token, CancellationToken cancellationToken)
    {
        if (Caller.UserId is not Guid userId)
        {
            return Failure(Result<AcceptWorkspaceInvitationResponse>.Failure("Authentication required.", ResultError.Unauthorized));
        }

        var result = await invitationService.AcceptAsync(userId, token, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }
}
