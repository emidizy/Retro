using Retro.Application.Common;
using Retro.Application.Retrospectives.Models;

namespace Retro.Application.Retrospectives.Interfaces;

public interface IRetrospectiveAccessPolicy
{
    Task<Result<RetrospectiveAccessContext>> GetAccessibleAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default);

    Task<Result<RetrospectiveAccessContext>> GetSummaryAccessibleAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default);

    Task<Result<RetrospectiveAccessContext>> RequireParticipantAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default);

    Task<Result<RetrospectiveAccessContext>> RequireFacilitatorAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default);

    Task<bool> IsWorkspaceMemberAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);

    Task<bool> CanAccessTeamAsync(Guid userId, Guid workspaceId, Guid teamId, CancellationToken cancellationToken = default);
}
