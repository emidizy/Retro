using Retro.Application.Common;
using Retro.Application.Workspaces.Dtos;

namespace Retro.Application.Workspaces.Interfaces;

public interface IWorkspaceInvitationService
{
    Task<Result<WorkspaceInvitationDto>> CreateAsync(
        Guid userId,
        Guid workspaceId,
        CreateWorkspaceInvitationRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<List<WorkspaceInvitationDto>>> ListPendingAsync(
        Guid userId,
        Guid workspaceId,
        CancellationToken cancellationToken = default);

    Task<Result<bool>> RevokeAsync(
        Guid userId,
        Guid workspaceId,
        Guid invitationId,
        CancellationToken cancellationToken = default);

    Task<Result<WorkspaceInvitationPreviewDto>> GetPreviewAsync(
        Guid userId,
        string token,
        CancellationToken cancellationToken = default);

    Task<Result<AcceptWorkspaceInvitationResponse>> AcceptAsync(
        Guid userId,
        string token,
        CancellationToken cancellationToken = default);
}
