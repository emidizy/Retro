using Retro.Domain.Workspaces.Enums;

namespace Retro.Application.Workspaces.Dtos;

public sealed class WorkspaceMemberDto
{
    public Guid Id { get; init; }

    public Guid UserId { get; init; }

    public required string Email { get; init; }

    public required string DisplayName { get; init; }

    public WorkspaceRole Role { get; init; }

    public DateTime JoinedAt { get; init; }
}
