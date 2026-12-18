using Retro.Domain.Workspaces.Enums;

namespace Retro.Application.Workspaces.Dtos;

public sealed class WorkspaceInvitationPreviewDto
{
    public required string WorkspaceName { get; init; }

    public string? Email { get; init; }

    public WorkspaceRole Role { get; init; }

    public DateTime ExpiresAt { get; init; }

    public bool EmailMatches { get; init; }
}
