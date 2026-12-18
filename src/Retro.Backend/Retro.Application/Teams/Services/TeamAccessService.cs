using Microsoft.EntityFrameworkCore;
using Retro.Application.Common;
using Retro.Application.Teams.Interfaces;
using Retro.Domain.Workspaces.Enums;

namespace Retro.Application.Teams.Services;

public sealed class TeamAccessService(IRetroDbContext db) : ITeamAccessService
{
    public async Task<bool> CanAccessTeamAsync(
        Guid userId,
        Guid workspaceId,
        Guid teamId,
        CancellationToken cancellationToken = default)
    {
        var scope = await db.WorkspaceMembers
            .AsNoTracking()
            .Where(member => member.WorkspaceId == workspaceId && member.UserId == userId)
            .Select(member => (TeamAccessScope?)member.TeamAccessScope)
            .SingleOrDefaultAsync(cancellationToken);

        if (scope is null)
        {
            return false;
        }

        if (scope == TeamAccessScope.AllTeams)
        {
            return true;
        }

        return await db.TeamMembers
            .AsNoTracking()
            .AnyAsync(
                teamMember => teamMember.TeamId == teamId && teamMember.UserId == userId,
                cancellationToken);
    }

    public async Task<Result<bool>> EnsureCanAccessTeamAsync(
        Guid userId,
        Guid workspaceId,
        Guid teamId,
        CancellationToken cancellationToken = default)
        => await CanAccessTeamAsync(userId, workspaceId, teamId, cancellationToken)
            ? Result<bool>.Success(true)
            : Result<bool>.Failure("Team not found.", ResultError.NotFound);
}
