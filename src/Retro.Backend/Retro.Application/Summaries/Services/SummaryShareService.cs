using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Retro.Application.Common;
using Retro.Application.Notifications.Interfaces;
using Retro.Application.Retrospectives.Interfaces;
using Retro.Application.Retrospectives.Models;
using Retro.Application.Summaries.Dtos;
using Retro.Application.Summaries.Interfaces;
using Retro.Application.Workspaces.Interfaces;
using Retro.Domain.Retrospectives.Enums;
using Retro.Domain.Summaries.Entities;
using Retro.Domain.Workspaces.Enums;

namespace Retro.Application.Summaries.Services;

public sealed class SummaryShareService(
    IRetroDbContext db,
    IRetrospectiveAccessPolicy accessPolicy,
    IPlanService planService,
    ITeamNotificationService teamNotificationService,
    ILogger<SummaryShareService> logger) : ISummaryShareService
{
    public async Task<Result<SummaryShareOptionsResponse>> GetOptionsAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        var accessible = await accessPolicy.GetAccessibleAsync(caller, retrospectiveId, cancellationToken);
        if (!accessible.IsSuccess)
        {
            return Result<SummaryShareOptionsResponse>.Failure(accessible.Message, accessible.Error);
        }

        var accessContext = accessible.Data!;
        if (accessContext.Status != RetrospectiveStatus.Completed)
        {
            return Result<SummaryShareOptionsResponse>.Failure(
                "Complete the retrospective before sharing its summary.",
                ResultError.Conflict);
        }

        var canManage = await CanManageSharesAsync(caller, accessContext, cancellationToken);
        var options = await BuildOptionsAsync(
            retrospectiveId,
            accessContext.WorkspaceId,
            canManage,
            cancellationToken);
        return Result<SummaryShareOptionsResponse>.Success(options);
    }

    public async Task<Result<SummaryShareOptionsResponse>> ShareAsync(
        CallerContext caller,
        Guid retrospectiveId,
        ShareSummaryRequest request,
        CancellationToken cancellationToken = default)
    {
        var accessible = await accessPolicy.GetAccessibleAsync(caller, retrospectiveId, cancellationToken);
        if (!accessible.IsSuccess)
        {
            return Result<SummaryShareOptionsResponse>.Failure(accessible.Message, accessible.Error);
        }

        var accessContext = accessible.Data!;
        if (accessContext.Status != RetrospectiveStatus.Completed)
        {
            return Result<SummaryShareOptionsResponse>.Failure(
                "Complete the retrospective before sharing its summary.",
                ResultError.Conflict);
        }

        if (!await CanManageSharesAsync(caller, accessContext, cancellationToken))
        {
            return Result<SummaryShareOptionsResponse>.Failure(
                "Only the facilitator or a workspace administrator can share this summary.",
                ResultError.Forbidden);
        }

        var workspacePlan = await GetWorkspacePlanAsync(accessContext.WorkspaceId, cancellationToken);
        var planCheck = await planService.EnsureSummarySharingAllowedAsync(workspacePlan, cancellationToken);
        if (!planCheck.IsSuccess)
        {
            return Result<SummaryShareOptionsResponse>.Failure(planCheck.Message, planCheck.Error);
        }

        var workspaceTeams = await db.Teams
            .AsNoTracking()
            .Where(team => team.WorkspaceId == accessContext.WorkspaceId)
            .Select(team => new { team.Id, team.Name })
            .ToListAsync(cancellationToken);
        var workspaceTeamIds = workspaceTeams.Select(team => team.Id).ToHashSet();

        List<Guid> targetTeamIds;
        if (request.AllTeams)
        {
            targetTeamIds = workspaceTeams.Select(team => team.Id).ToList();
        }
        else
        {
            targetTeamIds = request.TeamIds.Distinct().ToList();
            if (targetTeamIds.Count == 0)
            {
                return Result<SummaryShareOptionsResponse>.Failure("Select at least one team or all teams.");
            }

            if (targetTeamIds.Any(teamId => !workspaceTeamIds.Contains(teamId)))
            {
                return Result<SummaryShareOptionsResponse>.Failure(
                    "One or more selected teams do not belong to this workspace.",
                    ResultError.Invalid);
            }
        }

        var existingShares = await db.SummaryShares
            .Where(share => share.RetrospectiveId == retrospectiveId)
            .ToListAsync(cancellationToken);
        var existingTeamIds = existingShares.Select(share => share.TeamId).ToHashSet();
        var targetTeamIdSet = targetTeamIds.ToHashSet();

        var removedShares = existingShares
            .Where(share => !targetTeamIdSet.Contains(share.TeamId))
            .ToList();
        if (removedShares.Count > 0)
        {
            db.SummaryShares.RemoveRange(removedShares);
        }

        var newTeamIds = targetTeamIds
            .Where(teamId => !existingTeamIds.Contains(teamId))
            .ToList();
        foreach (var teamId in newTeamIds)
        {
            await db.SummaryShares.AddAsync(
                new SummaryShare(retrospectiveId, teamId, caller.UserId!.Value),
                cancellationToken);
        }

        if (removedShares.Count > 0 || newTeamIds.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        if (newTeamIds.Count > 0)
        {
            try
            {
                await teamNotificationService.NotifySummarySharedAsync(
                    retrospectiveId,
                    newTeamIds,
                    caller.UserId!.Value,
                    cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(
                    ex,
                    "Failed to send summary-share notifications for retrospective {RetrospectiveId}.",
                    retrospectiveId);
            }
        }

        var options = await BuildOptionsAsync(
            retrospectiveId,
            accessContext.WorkspaceId,
            true,
            cancellationToken);
        return Result<SummaryShareOptionsResponse>.Success(options);
    }

    private async Task<bool> CanManageSharesAsync(
        CallerContext caller,
        RetrospectiveAccessContext accessContext,
        CancellationToken cancellationToken)
    {
        if (!caller.UserId.HasValue)
        {
            return false;
        }

        if (caller.UserId.Value == accessContext.CreatedByUserId)
        {
            return true;
        }

        var role = await db.WorkspaceMembers
            .AsNoTracking()
            .Where(member =>
                member.WorkspaceId == accessContext.WorkspaceId &&
                member.UserId == caller.UserId.Value)
            .Select(member => (WorkspaceRole?)member.Role)
            .SingleOrDefaultAsync(cancellationToken);
        return role is WorkspaceRole.Owner or WorkspaceRole.Admin;
    }

    private Task<WorkspacePlan> GetWorkspacePlanAsync(
        Guid workspaceId,
        CancellationToken cancellationToken)
        => db.Workspaces
            .AsNoTracking()
            .Where(workspace => workspace.Id == workspaceId)
            .Select(workspace => workspace.Plan)
            .SingleAsync(cancellationToken);

    private async Task<SummaryShareOptionsResponse> BuildOptionsAsync(
        Guid retrospectiveId,
        Guid workspaceId,
        bool canManage,
        CancellationToken cancellationToken)
    {
        var workspacePlan = await GetWorkspacePlanAsync(workspaceId, cancellationToken);
        var planAllowed = await planService.EnsureSummarySharingAllowedAsync(workspacePlan, cancellationToken);
        if (!canManage)
        {
            return new SummaryShareOptionsResponse
            {
                WorkspaceId = workspaceId,
                AllowsSummarySharing = planAllowed.IsSuccess,
                CanManageShares = false,
                Teams = []
            };
        }

        var teams = await db.Teams
            .AsNoTracking()
            .Where(team => team.WorkspaceId == workspaceId)
            .OrderBy(team => team.Name)
            .Select(team => new { team.Id, team.Name })
            .ToListAsync(cancellationToken);
        var sharedTeamIds = await db.SummaryShares
            .AsNoTracking()
            .Where(share => share.RetrospectiveId == retrospectiveId)
            .Select(share => share.TeamId)
            .ToListAsync(cancellationToken);
        var sharedTeamIdSet = sharedTeamIds.ToHashSet();

        return new SummaryShareOptionsResponse
        {
            WorkspaceId = workspaceId,
            AllowsSummarySharing = planAllowed.IsSuccess,
            CanManageShares = true,
            Teams = teams
                .Select(team => new SummaryShareTeamDto
                {
                    Id = team.Id,
                    Name = team.Name,
                    IsShared = sharedTeamIdSet.Contains(team.Id)
                })
                .ToList()
        };
    }
}
