using Retro.Domain.Workspaces.Enums;

namespace Retro.Application.Workspaces.Dtos;

public sealed class WorkspaceInvitationDto
{
    public Guid Id { get; init; }

    public required string Email { get; init; }

    public WorkspaceRole Role { get; init; }

    public TeamAccessScope TeamAccessScope { get; init; }

    public IReadOnlyList<Guid> TeamIds { get; init; } = [];

    public DateTime CreatedAt { get; init; }

    public DateTime ExpiresAt { get; init; }

    public bool EmailSent { get; init; }

    public string? InviteLink { get; init; }
}
