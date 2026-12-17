using Retro.Application.Common;
using Retro.Application.Teams.Dtos;

namespace Retro.Application.Teams.Interfaces;

public interface ITeamService
{
    Task<Result<List<TeamDto>>> ListTeamsAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Result<TeamDto>> CreateTeamAsync(Guid userId, CreateTeamRequest request, CancellationToken cancellationToken = default);

    Task<Result<TeamDto>> GetTeamAsync(Guid userId, Guid teamId, CancellationToken cancellationToken = default);

    Task<Result<TeamDto>> UpdateTeamAsync(Guid userId, Guid teamId, UpdateTeamRequest request, CancellationToken cancellationToken = default);

    Task<Result<bool>> DeleteTeamAsync(Guid userId, Guid teamId, CancellationToken cancellationToken = default);
}
