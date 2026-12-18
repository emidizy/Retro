using Retro.Application.Common;
using Retro.Application.Summaries.Dtos;
using Retro.Application.Workspaces.Dtos;
using Retro.Domain.Retrospectives.Enums;
using Retro.Domain.Workspaces.Enums;

namespace Retro.Application.Workspaces.Interfaces;

public interface IPlanService
{
    Task<Result<List<PlanLimitDto>>> GetPlanLimitsAsync(CancellationToken cancellationToken = default);

    Task<Result<bool>> EnsureCanCreateWorkspaceAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Result<bool>> EnsureCanCreateTeamAsync(Guid workspaceId, CancellationToken cancellationToken = default);

    Task<Result<bool>> EnsureCanAddMemberAsync(Guid workspaceId, CancellationToken cancellationToken = default);

    Task<Result<bool>> EnsureCanAddParticipantAsync(Guid workspaceId, Guid retrospectiveId, CancellationToken cancellationToken = default);

    Task<Result<bool>> EnsureTemplateAllowedAsync(WorkspacePlan plan, RetrospectiveTemplate template, CancellationToken cancellationToken = default);

    Task<Result<bool>> EnsureCustomColumnsAllowedAsync(WorkspacePlan plan, CancellationToken cancellationToken = default);

    Task<Result<bool>> EnsureExportAllowedAsync(WorkspacePlan plan, ExportFormat format, CancellationToken cancellationToken = default);

    Task<Result<bool>> EnsureTeamNotificationsAllowedAsync(WorkspacePlan plan, CancellationToken cancellationToken = default);

    Task<Result<bool>> EnsureSummarySharingAllowedAsync(WorkspacePlan plan, CancellationToken cancellationToken = default);

    Task<DateTime?> GetHistoryCutoffAsync(WorkspacePlan plan, CancellationToken cancellationToken = default);
}
