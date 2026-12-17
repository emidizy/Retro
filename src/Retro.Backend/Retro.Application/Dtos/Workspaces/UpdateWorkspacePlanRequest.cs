using Retro.Domain.Enums;

namespace Retro.Application.Dtos.Workspaces;

public sealed class UpdateWorkspacePlanRequest
{
    public WorkspacePlan Plan { get; init; }
}
