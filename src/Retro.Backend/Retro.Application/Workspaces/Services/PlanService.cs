using Microsoft.EntityFrameworkCore;
using Retro.Application.Common;
using Retro.Application.Summaries.Dtos;
using Retro.Application.Workspaces.Dtos;
using Retro.Application.Workspaces.Interfaces;
using Retro.Domain.Retrospectives.Enums;
using Retro.Domain.Workspaces.Entities;
using Retro.Domain.Workspaces.Enums;

namespace Retro.Application.Workspaces.Services;

public sealed class PlanService(IRetroDbContext db) : IPlanService
{
    public async Task<Result<List<PlanLimitDto>>> GetPlanLimitsAsync(CancellationToken cancellationToken = default)
    {
        var limits = await db.PlanLimits
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return Result<List<PlanLimitDto>>.Success(
            limits
                .OrderBy(limit => limit.Plan)
                .Select(limit => new PlanLimitDto
                {
                    Plan = limit.Plan,
                    MaxWorkspaces = limit.MaxWorkspaces,
                    MaxTeamsPerWorkspace = limit.MaxTeamsPerWorkspace,
                    MaxMembersPerWorkspace = limit.MaxMembersPerWorkspace,
                    MaxParticipantsPerRetrospective = limit.MaxParticipantsPerRetrospective,
                    HistoryDays = limit.HistoryDays,
                    AllowsNonClassicTemplates = limit.AllowsNonClassicTemplates,
                    AllowsCustomColumns = limit.AllowsCustomColumns,
                    AllowsCsvExport = limit.AllowsCsvExport,
                    AllowsTeamNotifications = limit.AllowsTeamNotifications,
                    AllowsSummarySharing = limit.AllowsSummarySharing
                })
                .ToList());
    }

    public async Task<Result<bool>> EnsureCanCreateWorkspaceAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var freeLimit = await FindPlanLimitAsync(WorkspacePlan.Free, cancellationToken);
        if (freeLimit is null)
        {
            return MissingPlanLimitResult();
        }

        if (freeLimit.MaxWorkspaces is not int maxWorkspaces)
        {
            return Result<bool>.Success(true);
        }

        var freeWorkspaceCount = await db.Workspaces
            .AsNoTracking()
            .CountAsync(w => w.OwnerUserId == userId && w.Plan == WorkspacePlan.Free, cancellationToken);

        if (freeWorkspaceCount >= maxWorkspaces)
        {
            var message = maxWorkspaces == 1
                ? "The Free plan allows one workspace. Upgrade to Pro for more."
                : $"The Free plan allows up to {maxWorkspaces} workspaces. Upgrade to Pro for more.";
            return Result<bool>.Failure(message, ResultError.Forbidden);
        }

        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> EnsureCanCreateTeamAsync(Guid workspaceId, CancellationToken cancellationToken = default)
    {
        var plan = await db.Workspaces
            .AsNoTracking()
            .Where(w => w.Id == workspaceId)
            .Select(w => (WorkspacePlan?)w.Plan)
            .SingleOrDefaultAsync(cancellationToken);

        if (plan is null)
        {
            return Result<bool>.Failure("Workspace not found.", ResultError.NotFound);
        }

        var limit = await FindPlanLimitAsync(plan.Value, cancellationToken);
        if (limit is null)
        {
            return MissingPlanLimitResult();
        }

        if (limit.MaxTeamsPerWorkspace is int maxTeams)
        {
            var teamCount = await db.Teams.CountAsync(t => t.WorkspaceId == workspaceId, cancellationToken);
            if (teamCount >= maxTeams)
            {
                var message = maxTeams == 1
                    ? $"The {plan} plan allows one team per workspace. Upgrade to Pro for more."
                    : $"The {plan} plan allows up to {maxTeams} teams per workspace. Upgrade to Pro for more.";
                return Result<bool>.Failure(message, ResultError.Forbidden);
            }
        }

        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> EnsureCanAddMemberAsync(Guid workspaceId, CancellationToken cancellationToken = default)
    {
        var plan = await db.Workspaces
            .AsNoTracking()
            .Where(w => w.Id == workspaceId)
            .Select(w => (WorkspacePlan?)w.Plan)
            .SingleOrDefaultAsync(cancellationToken);

        if (plan is null)
        {
            return Result<bool>.Failure("Workspace not found.", ResultError.NotFound);
        }

        var limit = await FindPlanLimitAsync(plan.Value, cancellationToken);
        if (limit is null)
        {
            return MissingPlanLimitResult();
        }

        if (limit.MaxMembersPerWorkspace is int maxMembers)
        {
            var memberCount = await db.WorkspaceMembers.CountAsync(m => m.WorkspaceId == workspaceId, cancellationToken);
            if (memberCount >= maxMembers)
            {
                return Result<bool>.Failure(
                    $"The {plan} plan allows up to {maxMembers} members per workspace. Upgrade to Pro for more.",
                    ResultError.Forbidden);
            }
        }

        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> EnsureCanAddParticipantAsync(
        Guid workspaceId,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        var plan = await db.Workspaces
            .AsNoTracking()
            .Where(w => w.Id == workspaceId)
            .Select(w => (WorkspacePlan?)w.Plan)
            .SingleOrDefaultAsync(cancellationToken);

        if (plan is null)
        {
            return Result<bool>.Failure("Workspace not found.", ResultError.NotFound);
        }

        var limit = await FindPlanLimitAsync(plan.Value, cancellationToken);
        if (limit is null)
        {
            return MissingPlanLimitResult();
        }

        if (limit.MaxParticipantsPerRetrospective is int maxParticipants)
        {
            var participantCount = await db.Participants.CountAsync(p => p.RetrospectiveId == retrospectiveId, cancellationToken);
            if (participantCount >= maxParticipants)
            {
                return Result<bool>.Failure(
                    $"The {plan} plan allows up to {maxParticipants} participants per retrospective. Upgrade to Pro for more.",
                    ResultError.Forbidden);
            }
        }

        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> EnsureTemplateAllowedAsync(
        WorkspacePlan plan,
        RetrospectiveTemplate template,
        CancellationToken cancellationToken = default)
    {
        var limit = await FindPlanLimitAsync(plan, cancellationToken);
        if (limit is null)
        {
            return MissingPlanLimitResult();
        }

        if (!limit.AllowsNonClassicTemplates && template != RetrospectiveTemplate.Classic)
        {
            return Result<bool>.Failure("This template is available on the Pro plan.", ResultError.Forbidden);
        }

        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> EnsureCustomColumnsAllowedAsync(
        WorkspacePlan plan,
        CancellationToken cancellationToken = default)
    {
        var limit = await FindPlanLimitAsync(plan, cancellationToken);
        if (limit is null)
        {
            return MissingPlanLimitResult();
        }

        if (!limit.AllowsCustomColumns)
        {
            return Result<bool>.Failure("Custom tabs are available on the Pro plan.", ResultError.Forbidden);
        }

        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> EnsureExportAllowedAsync(
        WorkspacePlan plan,
        ExportFormat format,
        CancellationToken cancellationToken = default)
    {
        var limit = await FindPlanLimitAsync(plan, cancellationToken);
        if (limit is null)
        {
            return MissingPlanLimitResult();
        }

        if (!limit.AllowsCsvExport && format != ExportFormat.Markdown)
        {
            return Result<bool>.Failure("CSV export is available on the Pro plan.", ResultError.Forbidden);
        }

        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> EnsureTeamNotificationsAllowedAsync(
        WorkspacePlan plan,
        CancellationToken cancellationToken = default)
    {
        var limit = await FindPlanLimitAsync(plan, cancellationToken);
        if (limit is null)
        {
            return MissingPlanLimitResult();
        }

        if (!limit.AllowsTeamNotifications)
        {
            return Result<bool>.Failure("Team notifications are available on the Pro plan.", ResultError.Forbidden);
        }

        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> EnsureSummarySharingAllowedAsync(
        WorkspacePlan plan,
        CancellationToken cancellationToken = default)
    {
        var limit = await FindPlanLimitAsync(plan, cancellationToken);
        if (limit is null)
        {
            return MissingPlanLimitResult();
        }

        if (!limit.AllowsSummarySharing)
        {
            return Result<bool>.Failure("Summary sharing is available on the Pro plan.", ResultError.Forbidden);
        }

        return Result<bool>.Success(true);
    }

    public async Task<DateTime?> GetHistoryCutoffAsync(WorkspacePlan plan, CancellationToken cancellationToken = default)
    {
        var limit = await FindPlanLimitAsync(plan, cancellationToken)
            ?? throw new InvalidOperationException($"Plan limits are not configured for the '{plan}' plan.");
        return limit.HistoryDays is int historyDays ? DateTime.UtcNow.AddDays(-historyDays) : null;
    }

    private async Task<PlanLimit?> FindPlanLimitAsync(WorkspacePlan plan, CancellationToken cancellationToken)
        => await db.PlanLimits
            .AsNoTracking()
            .SingleOrDefaultAsync(p => p.Plan == plan, cancellationToken);

    private static Result<bool> MissingPlanLimitResult()
        => Result<bool>.Failure("Plan limits are not configured for this plan.", ResultError.Invalid);
}
