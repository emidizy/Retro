using Retro.Domain.Enums;

namespace Retro.Application.Dtos;

public sealed class TeamDto
{
    public Guid Id { get; init; }

    public Guid WorkspaceId { get; init; }

    public required string WorkspaceName { get; init; }

    public WorkspacePlan WorkspacePlan { get; init; }

    public required string Name { get; init; }

    public DateTime CreatedAt { get; init; }
}

public sealed class CreateTeamRequest
{
    public Guid WorkspaceId { get; init; }

    public required string Name { get; init; }
}

public sealed class UpdateTeamRequest
{
    public required string Name { get; init; }
}
