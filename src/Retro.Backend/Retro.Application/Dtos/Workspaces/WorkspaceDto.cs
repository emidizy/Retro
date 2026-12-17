using Retro.Domain.Enums;

namespace Retro.Application.Dtos.Workspaces;

public sealed class WorkspaceDto
{
    public Guid Id { get; init; }

    public required string Name { get; init; }

    public Guid OwnerUserId { get; init; }

    public WorkspacePlan Plan { get; init; }

    public WorkspaceRole Role { get; init; }

    public int MemberCount { get; init; }

    public int TeamCount { get; init; }

    public DateTime CreatedAt { get; init; }
}
