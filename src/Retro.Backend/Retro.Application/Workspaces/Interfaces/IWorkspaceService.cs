using Retro.Application.Common;
using Retro.Application.Workspaces.Dtos;
using Retro.Domain.Workspaces.Entities;

namespace Retro.Application.Workspaces.Interfaces;

public interface IWorkspaceService
{
    Task<Result<List<WorkspaceDto>>> ListWorkspacesAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Result<WorkspaceDto>> CreateWorkspaceAsync(Guid userId, CreateWorkspaceRequest request, CancellationToken cancellationToken = default);

    Task<Result<WorkspaceDto>> GetWorkspaceAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);

    Task<Result<List<WorkspaceMemberDto>>> GetMembersAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);

    Task<Result<WorkspaceMemberDto>> AddMemberAsync(Guid userId, Guid workspaceId, AddWorkspaceMemberRequest request, CancellationToken cancellationToken = default);

    Task<Result<bool>> RemoveMemberAsync(Guid userId, Guid workspaceId, Guid memberId, CancellationToken cancellationToken = default);

    Task<Result<WorkspaceDto>> UpdatePlanAsync(Guid userId, Guid workspaceId, UpdateWorkspacePlanRequest request, CancellationToken cancellationToken = default);

    Task<WorkspaceMember?> FindMembershipAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);

    Task<Workspace?> FindWorkspaceAsync(Guid workspaceId, CancellationToken cancellationToken = default);

    Task<Result<bool>> EnsureAdminAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);
}
