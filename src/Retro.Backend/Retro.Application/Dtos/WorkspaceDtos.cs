using Retro.Domain.Enums;

namespace Retro.Application.Dtos;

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

public sealed class CreateWorkspaceRequest
{
    public required string Name { get; init; }
}

public sealed class WorkspaceMemberDto
{
    public Guid Id { get; init; }

    public Guid UserId { get; init; }

    public required string Email { get; init; }

    public required string DisplayName { get; init; }

    public WorkspaceRole Role { get; init; }

    public DateTime JoinedAt { get; init; }
}

public sealed class AddWorkspaceMemberRequest
{
    public required string Email { get; init; }

    public WorkspaceRole Role { get; init; } = WorkspaceRole.Member;
}

public sealed class UpdateWorkspacePlanRequest
{
    public WorkspacePlan Plan { get; init; }
}
