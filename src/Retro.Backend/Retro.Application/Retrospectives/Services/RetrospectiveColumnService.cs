using Microsoft.EntityFrameworkCore;
using Retro.Application.Common;
using Retro.Application.Realtime.Dtos;
using Retro.Application.Realtime.Interfaces;
using Retro.Application.Retrospectives.Dtos;
using Retro.Application.Retrospectives.Interfaces;
using Retro.Application.Retrospectives.Mappings;
using Retro.Application.Retrospectives.Models;
using Retro.Domain.Retrospectives.Entities;
using Retro.Domain.Retrospectives.Enums;
using Retro.Application.Workspaces.Interfaces;

namespace Retro.Application.Retrospectives.Services;

public sealed class RetrospectiveColumnService(
    IRetroDbContext db,
    IRetrospectiveAccessPolicy accessPolicy,
    IPlanService planService,
    IRetrospectiveNotifier notifier) : IRetrospectiveColumnService
{
    private const int MaxTitleLength = 60;
    private const int MaxColumns = 10;

    public async Task<Result<RetrospectiveColumnDto>> CreateAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CreateColumnRequest request,
        CancellationToken cancellationToken = default)
    {
        var facilitator = await accessPolicy.RequireFacilitatorAsync(caller, retrospectiveId, cancellationToken);
        if (!facilitator.IsSuccess)
        {
            return Result<RetrospectiveColumnDto>.Failure(facilitator.Message, facilitator.Error);
        }

        var planCheck = await EnsurePlanAsync(facilitator.Data!, cancellationToken);
        if (!planCheck.IsSuccess)
        {
            return Result<RetrospectiveColumnDto>.Failure(planCheck.Message, planCheck.Error);
        }

        if (facilitator.Data!.Status == RetrospectiveStatus.Completed)
        {
            return Result<RetrospectiveColumnDto>.Failure("Completed retrospectives are read-only.", ResultError.Conflict);
        }

        var title = NormalizeTitle(request.Title);
        if (title is null)
        {
            return Result<RetrospectiveColumnDto>.Failure($"A tab title of up to {MaxTitleLength} characters is required.");
        }

        var columns = await db.RetrospectiveColumns
            .AsNoTracking()
            .Where(c => c.RetrospectiveId == retrospectiveId)
            .OrderBy(c => c.Position)
            .ToListAsync(cancellationToken);
        if (columns.Count >= MaxColumns)
        {
            return Result<RetrospectiveColumnDto>.Failure($"A retrospective can have up to {MaxColumns} tabs.", ResultError.Conflict);
        }

        if (columns.Any(c => string.Equals(c.Title, title, StringComparison.OrdinalIgnoreCase)))
        {
            return Result<RetrospectiveColumnDto>.Failure("A tab with that title already exists.", ResultError.Conflict);
        }

        var position = columns.Count == 0 ? 0 : columns.Max(c => c.Position) + 1;
        var column = new RetrospectiveColumn(retrospectiveId, title, position);
        await db.RetrospectiveColumns.AddAsync(column, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        var dto = column.ToDto();
        await notifier.ColumnCreatedAsync(retrospectiveId, dto, cancellationToken);
        return Result<RetrospectiveColumnDto>.Success(dto);
    }

    public async Task<Result<RetrospectiveColumnDto>> RenameAsync(
        CallerContext caller,
        Guid columnId,
        UpdateColumnRequest request,
        CancellationToken cancellationToken = default)
    {
        var column = await db.RetrospectiveColumns.SingleOrDefaultAsync(c => c.Id == columnId, cancellationToken);
        if (column is null)
        {
            return Result<RetrospectiveColumnDto>.Failure("Tab not found.", ResultError.NotFound);
        }

        var facilitator = await accessPolicy.RequireFacilitatorAsync(caller, column.RetrospectiveId, cancellationToken);
        if (!facilitator.IsSuccess)
        {
            return Result<RetrospectiveColumnDto>.Failure(facilitator.Message, facilitator.Error);
        }

        var planCheck = await EnsurePlanAsync(facilitator.Data!, cancellationToken);
        if (!planCheck.IsSuccess)
        {
            return Result<RetrospectiveColumnDto>.Failure(planCheck.Message, planCheck.Error);
        }

        if (facilitator.Data!.Status == RetrospectiveStatus.Completed)
        {
            return Result<RetrospectiveColumnDto>.Failure("Completed retrospectives are read-only.", ResultError.Conflict);
        }

        var title = NormalizeTitle(request.Title);
        if (title is null)
        {
            return Result<RetrospectiveColumnDto>.Failure($"A tab title of up to {MaxTitleLength} characters is required.");
        }

        var duplicate = await db.RetrospectiveColumns
            .AsNoTracking()
            .AnyAsync(
                c => c.RetrospectiveId == column.RetrospectiveId &&
                     c.Id != column.Id &&
                     c.Title.ToLower() == title.ToLower(),
                cancellationToken);
        if (duplicate)
        {
            return Result<RetrospectiveColumnDto>.Failure("A tab with that title already exists.", ResultError.Conflict);
        }

        column.Rename(title);
        await db.SaveChangesAsync(cancellationToken);
        var dto = column.ToDto();
        await notifier.ColumnUpdatedAsync(column.RetrospectiveId, dto, cancellationToken);
        return Result<RetrospectiveColumnDto>.Success(dto);
    }

    public async Task<Result<bool>> DeleteAsync(
        CallerContext caller,
        Guid columnId,
        CancellationToken cancellationToken = default)
    {
        var column = await db.RetrospectiveColumns.SingleOrDefaultAsync(c => c.Id == columnId, cancellationToken);
        if (column is null)
        {
            return Result<bool>.Failure("Tab not found.", ResultError.NotFound);
        }

        var facilitator = await accessPolicy.RequireFacilitatorAsync(caller, column.RetrospectiveId, cancellationToken);
        if (!facilitator.IsSuccess)
        {
            return Result<bool>.Failure(facilitator.Message, facilitator.Error);
        }

        var planCheck = await EnsurePlanAsync(facilitator.Data!, cancellationToken);
        if (!planCheck.IsSuccess)
        {
            return Result<bool>.Failure(planCheck.Message, planCheck.Error);
        }

        if (facilitator.Data!.Status == RetrospectiveStatus.Completed)
        {
            return Result<bool>.Failure("Completed retrospectives are read-only.", ResultError.Conflict);
        }

        var feedbackCount = await db.FeedbackItems
            .AsNoTracking()
            .CountAsync(f => f.ColumnId == columnId, cancellationToken);
        if (feedbackCount > 0)
        {
            return Result<bool>.Failure(
                $"This tab still has {feedbackCount} card{(feedbackCount == 1 ? string.Empty : "s")}. Move them manually before deleting the tab.",
                ResultError.Conflict);
        }

        var retrospectiveId = column.RetrospectiveId;
        var remaining = await db.RetrospectiveColumns
            .Where(c => c.RetrospectiveId == retrospectiveId && c.Id != columnId)
            .OrderBy(c => c.Position)
            .ToListAsync(cancellationToken);
        if (remaining.Count == 0)
        {
            return Result<bool>.Failure("A retrospective needs at least one tab.", ResultError.Conflict);
        }

        var drafts = await db.FeedbackDrafts
            .Where(d => d.ColumnId == columnId)
            .ToListAsync(cancellationToken);
        foreach (var draft in drafts)
        {
            draft.MoveToColumn(remaining[0].Id);
        }

        var columnGroups = await db.FeedbackGroups
            .Include(g => g.FeedbackItems)
            .Where(g => g.ColumnId == columnId)
            .ToListAsync(cancellationToken);
        foreach (var group in columnGroups)
        {
            foreach (var item in group.FeedbackItems)
            {
                item.AssignGroup(null);
            }

            db.FeedbackGroups.Remove(group);
        }

        db.RetrospectiveColumns.Remove(column);
        for (var index = 0; index < remaining.Count; index++)
        {
            remaining[index].SetPosition(index);
        }

        await db.SaveChangesAsync(cancellationToken);
        foreach (var group in columnGroups)
        {
            await notifier.FeedbackGroupDeletedAsync(
                retrospectiveId,
                new FeedbackGroupDeletedEvent { FeedbackGroupId = group.Id, RetrospectiveId = retrospectiveId },
                cancellationToken);
        }

        await notifier.ColumnDeletedAsync(
            retrospectiveId,
            new ColumnDeletedEvent { ColumnId = columnId, RetrospectiveId = retrospectiveId },
            cancellationToken);
        return Result<bool>.Success(true);
    }

    public async Task<Result<List<RetrospectiveColumnDto>>> ReorderAsync(
        CallerContext caller,
        Guid retrospectiveId,
        ReorderColumnsRequest request,
        CancellationToken cancellationToken = default)
    {
        var accessible = await accessPolicy.GetAccessibleAsync(caller, retrospectiveId, cancellationToken);
        if (!accessible.IsSuccess)
        {
            return Result<List<RetrospectiveColumnDto>>.Failure(accessible.Message, accessible.Error);
        }

        if (accessible.Data!.Status == RetrospectiveStatus.Completed)
        {
            return Result<List<RetrospectiveColumnDto>>.Failure(
                "Completed retrospectives are read-only.",
                ResultError.Conflict);
        }

        var columns = await db.RetrospectiveColumns
            .Where(c => c.RetrospectiveId == retrospectiveId)
            .OrderBy(c => c.Position)
            .ToListAsync(cancellationToken);
        var orderedIds = request.ColumnIds ?? [];
        if (orderedIds.Count != columns.Count ||
            orderedIds.Distinct().Count() != columns.Count ||
            columns.Any(column => !orderedIds.Contains(column.Id)))
        {
            return Result<List<RetrospectiveColumnDto>>.Failure(
                "The column order must include every tab exactly once.");
        }

        for (var index = 0; index < orderedIds.Count; index++)
        {
            var column = columns.Single(c => c.Id == orderedIds[index]);
            column.SetPosition(index);
        }

        await db.SaveChangesAsync(cancellationToken);
        var ordered = columns.OrderBy(c => c.Position).Select(c => c.ToDto()).ToList();
        await notifier.ColumnsReorderedAsync(retrospectiveId, ordered, cancellationToken);
        return Result<List<RetrospectiveColumnDto>>.Success(ordered);
    }

    private async Task<Result<bool>> EnsurePlanAsync(RetrospectiveAccessContext context, CancellationToken cancellationToken)
    {
        var plan = await db.Workspaces
            .AsNoTracking()
            .Where(w => w.Id == context.WorkspaceId)
            .Select(w => w.Plan)
            .SingleAsync(cancellationToken);
        return await planService.EnsureCustomColumnsAllowedAsync(plan, cancellationToken);
    }

    private static string? NormalizeTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return null;
        }

        var trimmed = title.Trim();
        return trimmed.Length > MaxTitleLength ? null : trimmed;
    }
}
