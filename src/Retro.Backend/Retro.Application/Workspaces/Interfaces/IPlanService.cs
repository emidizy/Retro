using Retro.Application.Common;
using Retro.Application.Summaries.Dtos;
using Retro.Domain.Retrospectives.Enums;
using Retro.Domain.Workspaces.Enums;

namespace Retro.Application.Workspaces.Interfaces;

public interface IPlanService
{
    Task<Result<bool>> EnsureCanCreateWorkspaceAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Result<bool>> EnsureCanCreateTeamAsync(Guid workspaceId, CancellationToken cancellationToken = default);

    Task<Result<bool>> EnsureCanAddMemberAsync(Guid workspaceId, CancellationToken cancellationToken = default);

    Result<bool> EnsureTemplateAllowed(WorkspacePlan plan, RetrospectiveTemplate template);

    Result<bool> EnsureCustomColumnsAllowed(WorkspacePlan plan);

    Result<bool> EnsureExportAllowed(WorkspacePlan plan, ExportFormat format);

    DateTime? GetHistoryCutoff(WorkspacePlan plan);
}
