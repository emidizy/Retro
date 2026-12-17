using Retro.Domain.Workspaces.Enums;

namespace Retro.Application.Workspaces.Dtos;

public sealed class AddWorkspaceMemberRequest
{
    public required string Email { get; init; }

    public WorkspaceRole Role { get; init; } = WorkspaceRole.Member;
}
