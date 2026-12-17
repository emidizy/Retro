using Microsoft.EntityFrameworkCore;
using Retro.Application.Dtos.Summaries;
using Retro.Domain.Enums;

namespace Retro.Application.Common;

public interface IPlanService
{
    Task<Result<bool>> EnsureCanCreateWorkspaceAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Result<bool>> EnsureCanCreateTeamAsync(Guid workspaceId, CancellationToken cancellationToken = default);

    Task<Result<bool>> EnsureCanAddMemberAsync(Guid workspaceId, CancellationToken cancellationToken = default);

    Result<bool> EnsureTemplateAllowed(WorkspacePlan plan, RetrospectiveTemplate template);

    Result<bool> EnsureExportAllowed(WorkspacePlan plan, ExportFormat format);

    DateTime? GetHistoryCutoff(WorkspacePlan plan);
}

public sealed class PlanService(IRetroDbContext db) : IPlanService
{
    private const int FreeMemberLimit = 8;
    private const int FreeTeamLimit = 1;
    private const int FreeHistoryDays = 30;

    public async Task<Result<bool>> EnsureCanCreateWorkspaceAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var plans = await db.Workspaces
            .AsNoTracking()
            .Where(w => w.OwnerUserId == userId)
            .Select(w => w.Plan)
            .ToListAsync(cancellationToken);

        if (plans.Count > 0 && plans.Any(p => p == WorkspacePlan.Free))
        {
            return Result<bool>.Failure("The Free plan allows one workspace. Upgrade to Pro for more.", ResultError.Forbidden);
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

        if (plan == WorkspacePlan.Free)
        {
            var teamCount = await db.Teams.CountAsync(t => t.WorkspaceId == workspaceId, cancellationToken);
            if (teamCount >= FreeTeamLimit)
            {
                return Result<bool>.Failure("The Free plan allows one team per workspace. Upgrade to Pro for more.", ResultError.Forbidden);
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

        if (plan == WorkspacePlan.Free)
        {
            var memberCount = await db.WorkspaceMembers.CountAsync(m => m.WorkspaceId == workspaceId, cancellationToken);
            if (memberCount >= FreeMemberLimit)
            {
                return Result<bool>.Failure($"The Free plan allows up to {FreeMemberLimit} members per workspace. Upgrade to Pro for more.", ResultError.Forbidden);
            }
        }

        return Result<bool>.Success(true);
    }

    public Result<bool> EnsureTemplateAllowed(WorkspacePlan plan, RetrospectiveTemplate template)
    {
        if (plan == WorkspacePlan.Free && template != RetrospectiveTemplate.Classic)
        {
            return Result<bool>.Failure("This template is available on the Pro plan.", ResultError.Forbidden);
        }

        return Result<bool>.Success(true);
    }

    public Result<bool> EnsureExportAllowed(WorkspacePlan plan, ExportFormat format)
    {
        if (plan == WorkspacePlan.Free && format != ExportFormat.Markdown)
        {
            return Result<bool>.Failure("CSV export is available on the Pro plan.", ResultError.Forbidden);
        }

        return Result<bool>.Success(true);
    }

    public DateTime? GetHistoryCutoff(WorkspacePlan plan)
        => plan == WorkspacePlan.Free ? DateTime.UtcNow.AddDays(-FreeHistoryDays) : null;
}
