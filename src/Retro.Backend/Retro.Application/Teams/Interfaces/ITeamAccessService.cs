using Retro.Application.Common;

namespace Retro.Application.Teams.Interfaces;

public interface ITeamAccessService
{
    Task<bool> CanAccessTeamAsync(Guid userId, Guid workspaceId, Guid teamId, CancellationToken cancellationToken = default);

    Task<Result<bool>> EnsureCanAccessTeamAsync(Guid userId, Guid workspaceId, Guid teamId, CancellationToken cancellationToken = default);
}
