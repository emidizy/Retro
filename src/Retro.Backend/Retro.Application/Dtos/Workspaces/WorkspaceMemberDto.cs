using Retro.Domain.Enums;

namespace Retro.Application.Dtos.Workspaces;

public sealed class WorkspaceMemberDto
{
    public Guid Id { get; init; }

    public Guid UserId { get; init; }

    public required string Email { get; init; }

    public required string DisplayName { get; init; }

    public WorkspaceRole Role { get; init; }

    public DateTime JoinedAt { get; init; }
}
