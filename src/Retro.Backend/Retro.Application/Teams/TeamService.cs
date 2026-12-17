using Microsoft.EntityFrameworkCore;
using Retro.Application.Common;
using Retro.Application.Dtos.Teams;
using Retro.Application.Workspaces;
using Retro.Domain.Entities;


namespace Retro.Application.Teams;

public interface ITeamService
{
    Task<Result<List<TeamDto>>> ListTeamsAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Result<TeamDto>> CreateTeamAsync(Guid userId, CreateTeamRequest request, CancellationToken cancellationToken = default);

    Task<Result<TeamDto>> GetTeamAsync(Guid userId, Guid teamId, CancellationToken cancellationToken = default);

    Task<Result<TeamDto>> UpdateTeamAsync(Guid userId, Guid teamId, UpdateTeamRequest request, CancellationToken cancellationToken = default);

    Task<Result<bool>> DeleteTeamAsync(Guid userId, Guid teamId, CancellationToken cancellationToken = default);
}

public sealed class TeamService(IRetroDbContext db, IWorkspaceService workspaceService, IPlanService planService) : ITeamService
{
    public async Task<Result<List<TeamDto>>> ListTeamsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var workspaceIds = await db.WorkspaceMembers
            .AsNoTracking()
            .Where(m => m.UserId == userId)
            .Select(m => m.WorkspaceId)
            .ToListAsync(cancellationToken);

        var teams = await db.Teams
            .AsNoTracking()
            .Include(t => t.Workspace)
            .Where(t => workspaceIds.Contains(t.WorkspaceId))
            .OrderBy(t => t.Workspace.Name)
            .ThenBy(t => t.Name)
            .ToListAsync(cancellationToken);

        return Result<List<TeamDto>>.Success(teams.Select(t => Map(t)).ToList());
    }

    public async Task<Result<TeamDto>> CreateTeamAsync(Guid userId, CreateTeamRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return Result<TeamDto>.Failure("Team name is required.");
        }

        var adminCheck = await workspaceService.EnsureAdminAsync(userId, request.WorkspaceId, cancellationToken);
        if (!adminCheck.IsSuccess)
        {
            return Result<TeamDto>.Failure(adminCheck.Message, adminCheck.Error);
        }

        var planCheck = await planService.EnsureCanCreateTeamAsync(request.WorkspaceId, cancellationToken);
        if (!planCheck.IsSuccess)
        {
            return Result<TeamDto>.Failure(planCheck.Message, planCheck.Error);
        }

        var workspace = await db.Workspaces.AsNoTracking().SingleAsync(w => w.Id == request.WorkspaceId, cancellationToken);
        var team = new Team(request.WorkspaceId, request.Name);
        await db.Teams.AddAsync(team, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return Result<TeamDto>.Success(Map(team, workspace));
    }

    public async Task<Result<TeamDto>> GetTeamAsync(Guid userId, Guid teamId, CancellationToken cancellationToken = default)
    {
        var team = await db.Teams
            .AsNoTracking()
            .Include(t => t.Workspace)
            .SingleOrDefaultAsync(t => t.Id == teamId, cancellationToken);
        if (team is null)
        {
            return Result<TeamDto>.Failure("Team not found.", ResultError.NotFound);
        }

        if (await workspaceService.FindMembershipAsync(userId, team.WorkspaceId, cancellationToken) is null)
        {
            return Result<TeamDto>.Failure("Team not found.", ResultError.NotFound);
        }

        return Result<TeamDto>.Success(Map(team));
    }

    public async Task<Result<TeamDto>> UpdateTeamAsync(Guid userId, Guid teamId, UpdateTeamRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return Result<TeamDto>.Failure("Team name is required.");
        }

        var team = await db.Teams
            .Include(t => t.Workspace)
            .SingleOrDefaultAsync(t => t.Id == teamId, cancellationToken);
        if (team is null)
        {
            return Result<TeamDto>.Failure("Team not found.", ResultError.NotFound);
        }

        var adminCheck = await workspaceService.EnsureAdminAsync(userId, team.WorkspaceId, cancellationToken);
        if (!adminCheck.IsSuccess)
        {
            return Result<TeamDto>.Failure(adminCheck.Message, adminCheck.Error);
        }

        team.Rename(request.Name);
        await db.SaveChangesAsync(cancellationToken);
        return Result<TeamDto>.Success(Map(team));
    }

    public async Task<Result<bool>> DeleteTeamAsync(Guid userId, Guid teamId, CancellationToken cancellationToken = default)
    {
        var team = await db.Teams.SingleOrDefaultAsync(t => t.Id == teamId, cancellationToken);
        if (team is null)
        {
            return Result<bool>.Failure("Team not found.", ResultError.NotFound);
        }

        var adminCheck = await workspaceService.EnsureAdminAsync(userId, team.WorkspaceId, cancellationToken);
        if (!adminCheck.IsSuccess)
        {
            return Result<bool>.Failure(adminCheck.Message, adminCheck.Error);
        }

        db.Teams.Remove(team);
        await db.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }

    private static TeamDto Map(Team team, Workspace? workspace = null)
    {
        var resolvedWorkspace = workspace ?? team.Workspace;
        return new TeamDto
        {
            Id = team.Id,
            WorkspaceId = team.WorkspaceId,
            WorkspaceName = resolvedWorkspace?.Name ?? string.Empty,
            WorkspacePlan = resolvedWorkspace?.Plan ?? default,
            Name = team.Name,
            CreatedAt = team.CreatedAt
        };
    }
}
