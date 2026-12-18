using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Retro.Application.Common;
using Retro.Application.Observability.Interfaces;
using Retro.Application.Workspaces.Dtos;
using Retro.Application.Workspaces.Interfaces;
using Retro.Domain.Teams.Entities;
using Retro.Domain.Workspaces.Entities;
using Retro.Domain.Workspaces.Enums;

namespace Retro.Application.Workspaces.Services;

public sealed class WorkspaceService(
    IRetroDbContext db,
    IPlanService planService,
    ILogger<WorkspaceService> logger,
    IRetroMetrics metrics) : IWorkspaceService
{
    public async Task<Result<List<WorkspaceDto>>> ListWorkspacesAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var memberships = await db.WorkspaceMembers
            .AsNoTracking()
            .Include(m => m.Workspace)
            .Where(m => m.UserId == userId)
            .OrderBy(m => m.Workspace.Name)
            .ToListAsync(cancellationToken);

        var workspaceIds = memberships.Select(m => m.WorkspaceId).ToList();
        var memberCounts = await db.WorkspaceMembers
            .AsNoTracking()
            .Where(m => workspaceIds.Contains(m.WorkspaceId))
            .GroupBy(m => m.WorkspaceId)
            .Select(g => new { WorkspaceId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.WorkspaceId, x => x.Count, cancellationToken);
        var teamCounts = await db.Teams
            .AsNoTracking()
            .Where(t => workspaceIds.Contains(t.WorkspaceId))
            .GroupBy(t => t.WorkspaceId)
            .Select(g => new { WorkspaceId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.WorkspaceId, x => x.Count, cancellationToken);

        return Result<List<WorkspaceDto>>.Success(
            memberships.Select(m => Map(m.Workspace, m.Role, memberCounts.GetValueOrDefault(m.WorkspaceId), teamCounts.GetValueOrDefault(m.WorkspaceId))).ToList());
    }

    public async Task<Result<WorkspaceDto>> CreateWorkspaceAsync(Guid userId, CreateWorkspaceRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return Result<WorkspaceDto>.Failure("Workspace name is required.");
        }

        var allowed = await planService.EnsureCanCreateWorkspaceAsync(userId, cancellationToken);
        if (!allowed.IsSuccess)
        {
            return Result<WorkspaceDto>.Failure(allowed.Message, allowed.Error);
        }

        var workspace = new Workspace(request.Name, userId);
        var membership = new WorkspaceMember(workspace.Id, userId, WorkspaceRole.Owner);
        await db.Workspaces.AddAsync(workspace, cancellationToken);
        await db.WorkspaceMembers.AddAsync(membership, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        metrics.WorkspaceCreated();

        return Result<WorkspaceDto>.Success(Map(workspace, WorkspaceRole.Owner, 1, 0));
    }

    public async Task<Result<WorkspaceDto>> GetWorkspaceAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
    {
        var membership = await db.WorkspaceMembers
            .AsNoTracking()
            .Include(m => m.Workspace)
            .SingleOrDefaultAsync(m => m.WorkspaceId == workspaceId && m.UserId == userId, cancellationToken);

        if (membership is null)
        {
            return Result<WorkspaceDto>.Failure("Workspace not found.", ResultError.NotFound);
        }

        var memberCount = await db.WorkspaceMembers.CountAsync(m => m.WorkspaceId == workspaceId, cancellationToken);
        var teamCount = await db.Teams.CountAsync(t => t.WorkspaceId == workspaceId, cancellationToken);
        return Result<WorkspaceDto>.Success(Map(membership.Workspace, membership.Role, memberCount, teamCount));
    }

    public async Task<Result<WorkspaceDto>> UpdateWorkspaceAsync(
        Guid userId,
        Guid workspaceId,
        UpdateWorkspaceRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return Result<WorkspaceDto>.Failure("Workspace name is required.");
        }

        var membership = await FindMembershipAsync(userId, workspaceId, cancellationToken);
        if (membership is null)
        {
            return Result<WorkspaceDto>.Failure("Workspace not found.", ResultError.NotFound);
        }

        if (membership.Role is not (WorkspaceRole.Owner or WorkspaceRole.Admin))
        {
            return Result<WorkspaceDto>.Failure("Only workspace owners and admins can rename the workspace.", ResultError.Forbidden);
        }

        var workspace = await db.Workspaces.SingleAsync(w => w.Id == workspaceId, cancellationToken);
        workspace.Rename(request.Name);
        await db.SaveChangesAsync(cancellationToken);

        var memberCount = await db.WorkspaceMembers.CountAsync(m => m.WorkspaceId == workspaceId, cancellationToken);
        var teamCount = await db.Teams.CountAsync(t => t.WorkspaceId == workspaceId, cancellationToken);
        return Result<WorkspaceDto>.Success(Map(workspace, membership.Role, memberCount, teamCount));
    }

    public async Task<Result<bool>> DeleteWorkspaceAsync(
        Guid userId,
        Guid workspaceId,
        CancellationToken cancellationToken = default)
    {
        var membership = await FindMembershipAsync(userId, workspaceId, cancellationToken);
        if (membership is null)
        {
            return Result<bool>.Failure("Workspace not found.", ResultError.NotFound);
        }

        if (membership.Role != WorkspaceRole.Owner)
        {
            return Result<bool>.Failure("Only the workspace owner can delete the workspace.", ResultError.Forbidden);
        }

        var workspace = await db.Workspaces.SingleAsync(w => w.Id == workspaceId, cancellationToken);
        db.Workspaces.Remove(workspace);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Workspace {WorkspaceId} deleted", workspaceId);
        return Result<bool>.Success(true);
    }

    public async Task<Result<WorkspaceMemberPageDto>> GetMembersAsync(
        Guid userId,
        Guid workspaceId,
        int page = 1,
        int pageSize = 10,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        if (page < 1)
        {
            return Result<WorkspaceMemberPageDto>.Failure("Page must be at least 1.");
        }

        if (pageSize is < 1 or > 50)
        {
            return Result<WorkspaceMemberPageDto>.Failure("Page size must be between 1 and 50.");
        }

        var membership = await FindMembershipAsync(userId, workspaceId, cancellationToken);
        if (membership is null)
        {
            return Result<WorkspaceMemberPageDto>.Failure("Workspace not found.", ResultError.NotFound);
        }

        var canViewEmails = membership.Role is WorkspaceRole.Owner or WorkspaceRole.Admin;
        var query = db.WorkspaceMembers
            .AsNoTracking()
            .Where(m => m.WorkspaceId == workspaceId);
        var searchTerm = search?.Trim();
        if (!string.IsNullOrEmpty(searchTerm))
        {
            var lowered = searchTerm.ToLowerInvariant();
            query = canViewEmails
                ? query.Where(m =>
                    m.User.DisplayName.ToLower().Contains(lowered) ||
                    m.User.Email.ToLower().Contains(lowered))
                : query.Where(m => m.User.DisplayName.ToLower().Contains(lowered));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)pageSize);
        var skip = (long)(page - 1) * pageSize;
        var memberRows = skip >= int.MaxValue
            ? []
            : await query
                .OrderBy(m => m.JoinedAt)
                .ThenBy(m => m.Id)
                .Skip((int)skip)
                .Take(pageSize)
                .Select(m => new
                {
                    m.Id,
                    m.UserId,
                    Email = canViewEmails || m.UserId == userId ? m.User.Email : null,
                    DisplayName = m.User.DisplayName,
                    m.Role,
                    m.TeamAccessScope,
                    m.JoinedAt
                })
                .ToListAsync(cancellationToken);

        var workspaceTeamIds = await db.Teams
            .AsNoTracking()
            .Where(team => team.WorkspaceId == workspaceId)
            .Select(team => team.Id)
            .ToListAsync(cancellationToken);
        var memberUserIds = memberRows.Select(m => m.UserId).ToList();
        var teamAssignments = memberUserIds.Count == 0
            ? []
            : await db.TeamMembers
                .AsNoTracking()
                .Where(teamMember =>
                    memberUserIds.Contains(teamMember.UserId) &&
                    workspaceTeamIds.Contains(teamMember.TeamId))
                .Select(teamMember => new { teamMember.UserId, teamMember.TeamId })
                .ToListAsync(cancellationToken);
        var assignmentsByUser = teamAssignments
            .GroupBy(teamMember => teamMember.UserId)
            .ToDictionary(group => group.Key, group => group.Select(item => item.TeamId).ToList());

        var members = memberRows
            .Select(m => new WorkspaceMemberDto
            {
                Id = m.Id,
                Email = m.Email,
                DisplayName = m.DisplayName,
                Role = m.Role,
                TeamAccessScope = m.TeamAccessScope,
                TeamIds = m.TeamAccessScope == TeamAccessScope.SelectedTeams
                    ? assignmentsByUser.GetValueOrDefault(m.UserId, [])
                    : [],
                IsCurrentUser = m.UserId == userId,
                JoinedAt = m.JoinedAt
            })
            .ToList();

        return Result<WorkspaceMemberPageDto>.Success(new WorkspaceMemberPageDto
        {
            Items = members,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages
        });
    }

    public async Task<Result<WorkspaceMemberDto>> AddMemberAsync(
        Guid userId,
        Guid workspaceId,
        AddWorkspaceMemberRequest request,
        CancellationToken cancellationToken = default)
    {
        var adminCheck = await EnsureAdminAsync(userId, workspaceId, cancellationToken);
        if (!adminCheck.IsSuccess)
        {
            return Result<WorkspaceMemberDto>.Failure(adminCheck.Message, adminCheck.Error);
        }

        if (request.Role == WorkspaceRole.Owner)
        {
            return Result<WorkspaceMemberDto>.Failure("The owner role cannot be assigned.");
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var targetUser = await db.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(u => u.Email.ToLower() == email, cancellationToken);
        if (targetUser is null)
        {
            return Result<WorkspaceMemberDto>.Failure("The user could not be added to this workspace.", ResultError.Conflict);
        }

        var existing = await db.WorkspaceMembers
            .AsNoTracking()
            .AnyAsync(m => m.WorkspaceId == workspaceId && m.UserId == targetUser.Id, cancellationToken);
        if (existing)
        {
            return Result<WorkspaceMemberDto>.Failure("The user could not be added to this workspace.", ResultError.Conflict);
        }

        var seatCheck = await planService.EnsureCanAddMemberAsync(workspaceId, cancellationToken);
        if (!seatCheck.IsSuccess)
        {
            return Result<WorkspaceMemberDto>.Failure(seatCheck.Message, seatCheck.Error);
        }

        var teamAccessScope = request.Role is WorkspaceRole.Owner or WorkspaceRole.Admin
            ? TeamAccessScope.AllTeams
            : request.TeamAccessScope;
        var selectedTeamIds = new List<Guid>();
        if (teamAccessScope == TeamAccessScope.SelectedTeams)
        {
            selectedTeamIds = request.TeamIds.Distinct().ToList();
            if (selectedTeamIds.Count == 0)
            {
                return Result<WorkspaceMemberDto>.Failure("Select at least one team or all teams.");
            }

            var validTeamIds = await db.Teams
                .AsNoTracking()
                .Where(team => team.WorkspaceId == workspaceId && selectedTeamIds.Contains(team.Id))
                .Select(team => team.Id)
                .ToListAsync(cancellationToken);
            if (validTeamIds.Count != selectedTeamIds.Count)
            {
                return Result<WorkspaceMemberDto>.Failure(
                    "One or more selected teams do not belong to this workspace.",
                    ResultError.Invalid);
            }

            selectedTeamIds = validTeamIds;
        }

        var member = new WorkspaceMember(workspaceId, targetUser.Id, request.Role, teamAccessScope);
        await db.WorkspaceMembers.AddAsync(member, cancellationToken);
        foreach (var teamId in selectedTeamIds)
        {
            await db.TeamMembers.AddAsync(new TeamMember(teamId, targetUser.Id), cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        metrics.WorkspaceMemberAdded();

        return Result<WorkspaceMemberDto>.Success(new WorkspaceMemberDto
        {
            Id = member.Id,
            Email = targetUser.Email,
            DisplayName = targetUser.DisplayName,
            Role = member.Role,
            TeamAccessScope = member.TeamAccessScope,
            TeamIds = selectedTeamIds,
            IsCurrentUser = targetUser.Id == userId,
            JoinedAt = member.JoinedAt
        });
    }

    public async Task<Result<bool>> RemoveMemberAsync(Guid userId, Guid workspaceId, Guid memberId, CancellationToken cancellationToken = default)
    {
        var adminCheck = await EnsureAdminAsync(userId, workspaceId, cancellationToken);
        if (!adminCheck.IsSuccess)
        {
            return Result<bool>.Failure(adminCheck.Message, adminCheck.Error);
        }

        var member = await db.WorkspaceMembers
            .SingleOrDefaultAsync(m => m.Id == memberId && m.WorkspaceId == workspaceId, cancellationToken);
        if (member is null)
        {
            return Result<bool>.Failure("Member not found.", ResultError.NotFound);
        }

        if (member.Role == WorkspaceRole.Owner)
        {
            return Result<bool>.Failure("The workspace owner cannot be removed.");
        }

        if (member.UserId == userId)
        {
            return Result<bool>.Failure("You cannot remove yourself from the workspace.", ResultError.Forbidden);
        }

        var workspaceTeamIds = await db.Teams
            .AsNoTracking()
            .Where(team => team.WorkspaceId == workspaceId)
            .Select(team => team.Id)
            .ToListAsync(cancellationToken);
        var teamAssignments = await db.TeamMembers
            .Where(teamMember =>
                teamMember.UserId == member.UserId &&
                workspaceTeamIds.Contains(teamMember.TeamId))
            .ToListAsync(cancellationToken);
        if (teamAssignments.Count > 0)
        {
            db.TeamMembers.RemoveRange(teamAssignments);
        }

        db.WorkspaceMembers.Remove(member);
        await db.SaveChangesAsync(cancellationToken);
        metrics.WorkspaceMemberRemoved();
        return Result<bool>.Success(true);
    }

    public async Task<Result<WorkspaceDto>> UpdatePlanAsync(
        Guid userId,
        Guid workspaceId,
        UpdateWorkspacePlanRequest request,
        CancellationToken cancellationToken = default)
    {
        var membership = await FindMembershipAsync(userId, workspaceId, cancellationToken);
        if (membership is null)
        {
            return Result<WorkspaceDto>.Failure("Workspace not found.", ResultError.NotFound);
        }

        if (membership.Role != WorkspaceRole.Owner)
        {
            return Result<WorkspaceDto>.Failure("Only the workspace owner can change the plan.", ResultError.Forbidden);
        }

        var workspace = await db.Workspaces.SingleAsync(w => w.Id == workspaceId, cancellationToken);
        workspace.ChangePlan(request.Plan);
        await db.SaveChangesAsync(cancellationToken);
        metrics.WorkspacePlanChanged(request.Plan.ToString());
        logger.LogInformation("Workspace {WorkspaceId} plan changed to {Plan}", workspaceId, request.Plan);

        var memberCount = await db.WorkspaceMembers.CountAsync(m => m.WorkspaceId == workspaceId, cancellationToken);
        var teamCount = await db.Teams.CountAsync(t => t.WorkspaceId == workspaceId, cancellationToken);
        return Result<WorkspaceDto>.Success(Map(workspace, WorkspaceRole.Owner, memberCount, teamCount));
    }

    public Task<WorkspaceMember?> FindMembershipAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
        => db.WorkspaceMembers
            .AsNoTracking()
            .SingleOrDefaultAsync(m => m.WorkspaceId == workspaceId && m.UserId == userId, cancellationToken);

    public Task<bool> IsMemberAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
        => db.WorkspaceMembers
            .AsNoTracking()
            .AnyAsync(m => m.WorkspaceId == workspaceId && m.UserId == userId, cancellationToken);

    public Task<Workspace?> FindWorkspaceAsync(Guid workspaceId, CancellationToken cancellationToken = default)
        => db.Workspaces.AsNoTracking().SingleOrDefaultAsync(w => w.Id == workspaceId, cancellationToken);

    public async Task<Result<bool>> EnsureAdminAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
    {
        var membership = await FindMembershipAsync(userId, workspaceId, cancellationToken);
        if (membership is null)
        {
            return Result<bool>.Failure("Workspace not found.", ResultError.NotFound);
        }

        if (membership.Role is not (WorkspaceRole.Owner or WorkspaceRole.Admin))
        {
            return Result<bool>.Failure("Workspace administrator access is required.", ResultError.Forbidden);
        }

        return Result<bool>.Success(true);
    }

    private static WorkspaceDto Map(Workspace workspace, WorkspaceRole role, int memberCount, int teamCount) => new()
    {
        Id = workspace.Id,
        Name = workspace.Name,
        Plan = workspace.Plan,
        Role = role,
        MemberCount = memberCount,
        TeamCount = teamCount,
        CreatedAt = workspace.CreatedAt
    };
}
