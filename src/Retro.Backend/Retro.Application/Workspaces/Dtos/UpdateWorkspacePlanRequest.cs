using Retro.Domain.Workspaces.Enums;

namespace Retro.Application.Workspaces.Dtos;

public sealed class UpdateWorkspacePlanRequest
{
    public WorkspacePlan Plan { get; init; }
}
