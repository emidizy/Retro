using Retro.Domain.Enums;

namespace Retro.Application.Dtos.Workspaces;

public sealed class AddWorkspaceMemberRequest
{
    public required string Email { get; init; }

    public WorkspaceRole Role { get; init; } = WorkspaceRole.Member;
}
