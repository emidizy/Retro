using Microsoft.EntityFrameworkCore;
using Retro.Application.Common;
using Retro.Application.Dtos.Workspaces;
using Retro.Domain.Entities;
using Retro.Domain.Enums;

namespace Retro.Application.Workspaces;

public interface IWorkspaceService
{
    Task<Result<List<WorkspaceDto>>> ListWorkspacesAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Result<WorkspaceDto>> CreateWorkspaceAsync(Guid userId, CreateWorkspaceRequest request, CancellationToken cancellationToken = default);

    Task<Result<WorkspaceDto>> GetWorkspaceAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);

    Task<Result<List<WorkspaceMemberDto>>> GetMembersAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);

    Task<Result<WorkspaceMemberDto>> AddMemberAsync(Guid userId, Guid workspaceId, AddWorkspaceMemberRequest request, CancellationToken cancellationToken = default);

    Task<Result<bool>> RemoveMemberAsync(Guid userId, Guid workspaceId, Guid memberId, CancellationToken cancellationToken = default);

    Task<Result<WorkspaceDto>> UpdatePlanAsync(Guid userId, Guid workspaceId, UpdateWorkspacePlanRequest request, CancellationToken cancellationToken = default);

    Task<WorkspaceMember?> FindMembershipAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);

    Task<Workspace?> FindWorkspaceAsync(Guid workspaceId, CancellationToken cancellationToken = default);

    Task<Result<bool>> EnsureAdminAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);
}

public sealed class WorkspaceService(IRetroDbContext db, IPlanService planService) : IWorkspaceService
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

    public async Task<Result<List<WorkspaceMemberDto>>> GetMembersAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
    {
        if (await FindMembershipAsync(userId, workspaceId, cancellationToken) is null)
        {
            return Result<List<WorkspaceMemberDto>>.Failure("Workspace not found.", ResultError.NotFound);
        }

        var members = await db.WorkspaceMembers
            .AsNoTracking()
            .Include(m => m.User)
            .Where(m => m.WorkspaceId == workspaceId)
            .OrderBy(m => m.JoinedAt)
            .Select(m => new WorkspaceMemberDto
            {
                Id = m.Id,
                UserId = m.UserId,
                Email = m.User.Email,
                DisplayName = m.User.DisplayName,
                Role = m.Role,
                JoinedAt = m.JoinedAt
            })
            .ToListAsync(cancellationToken);

        return Result<List<WorkspaceMemberDto>>.Success(members);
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
            return Result<WorkspaceMemberDto>.Failure("No user with that email has signed in yet.", ResultError.NotFound);
        }

        var existing = await db.WorkspaceMembers
            .AsNoTracking()
            .AnyAsync(m => m.WorkspaceId == workspaceId && m.UserId == targetUser.Id, cancellationToken);
        if (existing)
        {
            return Result<WorkspaceMemberDto>.Failure("The user is already a member of this workspace.", ResultError.Conflict);
        }

        var seatCheck = await planService.EnsureCanAddMemberAsync(workspaceId, cancellationToken);
        if (!seatCheck.IsSuccess)
        {
            return Result<WorkspaceMemberDto>.Failure(seatCheck.Message, seatCheck.Error);
        }

        var member = new WorkspaceMember(workspaceId, targetUser.Id, request.Role);
        await db.WorkspaceMembers.AddAsync(member, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return Result<WorkspaceMemberDto>.Success(new WorkspaceMemberDto
        {
            Id = member.Id,
            UserId = targetUser.Id,
            Email = targetUser.Email,
            DisplayName = targetUser.DisplayName,
            Role = member.Role,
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

        db.WorkspaceMembers.Remove(member);
        await db.SaveChangesAsync(cancellationToken);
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

        var memberCount = await db.WorkspaceMembers.CountAsync(m => m.WorkspaceId == workspaceId, cancellationToken);
        var teamCount = await db.Teams.CountAsync(t => t.WorkspaceId == workspaceId, cancellationToken);
        return Result<WorkspaceDto>.Success(Map(workspace, WorkspaceRole.Owner, memberCount, teamCount));
    }

    public Task<WorkspaceMember?> FindMembershipAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
        => db.WorkspaceMembers
            .AsNoTracking()
            .SingleOrDefaultAsync(m => m.WorkspaceId == workspaceId && m.UserId == userId, cancellationToken);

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
        OwnerUserId = workspace.OwnerUserId,
        Plan = workspace.Plan,
        Role = role,
        MemberCount = memberCount,
        TeamCount = teamCount,
        CreatedAt = workspace.CreatedAt
    };
}
