using Retro.Domain.Workspaces.Enums;

namespace Retro.Application.Workspaces.Dtos;

public sealed class WorkspaceMemberDto
{
    public Guid Id { get; init; }

    public string? Email { get; init; }

    public required string DisplayName { get; init; }

    public WorkspaceRole Role { get; init; }

    public TeamAccessScope TeamAccessScope { get; init; }

    public IReadOnlyList<Guid> TeamIds { get; init; } = [];

    public bool IsCurrentUser { get; init; }

    public DateTime JoinedAt { get; init; }
}
