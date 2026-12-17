using Retro.Domain.Enums;

namespace Retro.Application.Dtos.Teams;

public sealed class TeamDto
{
    public Guid Id { get; init; }

    public Guid WorkspaceId { get; init; }

    public required string WorkspaceName { get; init; }

    public WorkspacePlan WorkspacePlan { get; init; }

    public required string Name { get; init; }

    public DateTime CreatedAt { get; init; }
}
