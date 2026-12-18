using Microsoft.AspNetCore.Mvc;
using Retro.Application.Common;
using Retro.Application.Workspaces.Dtos;
using Retro.Application.Workspaces.Interfaces;

namespace Retro.WebApi.Controllers;

[Route("api/workspaces")]
public sealed class WorkspacesController(
    IWorkspaceService workspaceService,
    IWorkspaceInvitationService workspaceInvitationService) : BaseController
{
    [HttpGet]
    public async Task<IActionResult> GetWorkspaces(CancellationToken cancellationToken)
    {
        if (Caller.UserId is not Guid userId)
        {
            return Failure(Result<List<WorkspaceDto>>.Failure("Authentication required.", ResultError.Unauthorized));
        }

        var result = await workspaceService.ListWorkspacesAsync(userId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost]
    public async Task<IActionResult> CreateWorkspace([FromBody] CreateWorkspaceRequest request, CancellationToken cancellationToken)
    {
        if (Caller.UserId is not Guid userId)
        {
            return Failure(Result<WorkspaceDto>.Failure("Authentication required.", ResultError.Unauthorized));
        }

        var result = await workspaceService.CreateWorkspaceAsync(userId, request, cancellationToken);
        return result.IsSuccess ? Created(result) : Failure(result);
    }

    [HttpGet("{workspaceId:guid}")]
    public async Task<IActionResult> GetWorkspace(Guid workspaceId, CancellationToken cancellationToken)
    {
        if (Caller.UserId is not Guid userId)
        {
            return Failure(Result<WorkspaceDto>.Failure("Authentication required.", ResultError.Unauthorized));
        }

        var result = await workspaceService.GetWorkspaceAsync(userId, workspaceId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPut("{workspaceId:guid}")]
    public async Task<IActionResult> UpdateWorkspace(
        Guid workspaceId,
        [FromBody] UpdateWorkspaceRequest request,
        CancellationToken cancellationToken)
    {
        if (Caller.UserId is not Guid userId)
        {
            return Failure(Result<WorkspaceDto>.Failure("Authentication required.", ResultError.Unauthorized));
        }

        var result = await workspaceService.UpdateWorkspaceAsync(userId, workspaceId, request, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpDelete("{workspaceId:guid}")]
    public async Task<IActionResult> DeleteWorkspace(Guid workspaceId, CancellationToken cancellationToken)
    {
        if (Caller.UserId is not Guid userId)
        {
            return Failure(Result<bool>.Failure("Authentication required.", ResultError.Unauthorized));
        }

        var result = await workspaceService.DeleteWorkspaceAsync(userId, workspaceId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpGet("{workspaceId:guid}/members")]
    public async Task<IActionResult> GetMembers(
        Guid workspaceId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        if (Caller.UserId is not Guid userId)
        {
            return Failure(Result<WorkspaceMemberPageDto>.Failure("Authentication required.", ResultError.Unauthorized));
        }

        var result = await workspaceService.GetMembersAsync(
            userId,
            workspaceId,
            page,
            pageSize,
            search,
            cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpGet("{workspaceId:guid}/invitations")]
    public async Task<IActionResult> GetInvitations(Guid workspaceId, CancellationToken cancellationToken)
    {
        if (Caller.UserId is not Guid userId)
        {
            return Failure(Result<List<WorkspaceInvitationDto>>.Failure("Authentication required.", ResultError.Unauthorized));
        }

        var result = await workspaceInvitationService.ListPendingAsync(userId, workspaceId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPost("{workspaceId:guid}/invitations")]
    public async Task<IActionResult> CreateInvitation(
        Guid workspaceId,
        [FromBody] CreateWorkspaceInvitationRequest request,
        CancellationToken cancellationToken)
    {
        if (Caller.UserId is not Guid userId)
        {
            return Failure(Result<WorkspaceInvitationDto>.Failure("Authentication required.", ResultError.Unauthorized));
        }

        var result = await workspaceInvitationService.CreateAsync(userId, workspaceId, request, cancellationToken);
        return result.IsSuccess ? Created(result) : Failure(result);
    }

    [HttpDelete("{workspaceId:guid}/invitations/{invitationId:guid}")]
    public async Task<IActionResult> RevokeInvitation(
        Guid workspaceId,
        Guid invitationId,
        CancellationToken cancellationToken)
    {
        if (Caller.UserId is not Guid userId)
        {
            return Failure(Result<bool>.Failure("Authentication required.", ResultError.Unauthorized));
        }

        var result = await workspaceInvitationService.RevokeAsync(userId, workspaceId, invitationId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpDelete("{workspaceId:guid}/members/{memberId:guid}")]
    public async Task<IActionResult> RemoveMember(Guid workspaceId, Guid memberId, CancellationToken cancellationToken)
    {
        if (Caller.UserId is not Guid userId)
        {
            return Failure(Result<bool>.Failure("Authentication required.", ResultError.Unauthorized));
        }

        var result = await workspaceService.RemoveMemberAsync(userId, workspaceId, memberId, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }

    [HttpPut("{workspaceId:guid}/plan")]
    public async Task<IActionResult> UpdatePlan(Guid workspaceId, [FromBody] UpdateWorkspacePlanRequest request, CancellationToken cancellationToken)
    {
        if (Caller.UserId is not Guid userId)
        {
            return Failure(Result<WorkspaceDto>.Failure("Authentication required.", ResultError.Unauthorized));
        }

        var result = await workspaceService.UpdatePlanAsync(userId, workspaceId, request, cancellationToken);
        return result.IsSuccess ? Ok(result) : Failure(result);
    }
}
