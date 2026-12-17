using Microsoft.EntityFrameworkCore;
using Retro.Application.Common;
using Retro.Application.Dtos.ActionItems;
using Retro.Application.Dtos.Realtime;
using Retro.Application.Mappings;
using Retro.Application.Retrospectives;
using Retro.Domain.Entities;
using Retro.Domain.Enums;

namespace Retro.Application.ActionItems;

public interface IActionItemService
{
    Task<Result<List<ActionItemDto>>> GetActionsAsync(CallerContext caller, Guid retrospectiveId, CancellationToken cancellationToken = default);

    Task<Result<ActionItemDto>> CreateAsync(CallerContext caller, Guid retrospectiveId, CreateActionItemRequest request, CancellationToken cancellationToken = default);

    Task<Result<ActionItemDto>> UpdateAsync(CallerContext caller, Guid actionId, UpdateActionItemRequest request, CancellationToken cancellationToken = default);

    Task<Result<bool>> DeleteAsync(CallerContext caller, Guid actionId, CancellationToken cancellationToken = default);
}

public sealed class ActionItemService(
    IRetroDbContext db,
    IRetrospectiveAccessService accessService,
    IRetrospectiveNotifier notifier) : IActionItemService
{
    private const int MaxDescriptionLength = 1000;

    public async Task<Result<List<ActionItemDto>>> GetActionsAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        var accessible = await accessService.GetAccessibleAsync(caller, retrospectiveId, cancellationToken);
        if (!accessible.IsSuccess)
        {
            return Result<List<ActionItemDto>>.Failure(accessible.Message, accessible.Error);
        }

        var actions = await db.ActionItems
            .AsNoTracking()
            .Include(a => a.AssignedToParticipant)
            .Where(a => a.RetrospectiveId == retrospectiveId)
            .OrderBy(a => a.CreatedAt)
            .ToListAsync(cancellationToken);

        return Result<List<ActionItemDto>>.Success(actions.Select(a => a.ToDto()).ToList());
    }

    public async Task<Result<ActionItemDto>> CreateAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CreateActionItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var retrospective = await db.Retrospectives.SingleOrDefaultAsync(r => r.Id == retrospectiveId, cancellationToken);
        if (retrospective is null)
        {
            return Result<ActionItemDto>.Failure("Retrospective not found.", ResultError.NotFound);
        }

        if (!await accessService.IsFacilitatorAsync(caller, retrospective, cancellationToken))
        {
            return Result<ActionItemDto>.Failure("Only the facilitator can create action items.", ResultError.Forbidden);
        }

        if (retrospective.Status != RetrospectiveStatus.Discussing)
        {
            return Result<ActionItemDto>.Failure("Action items can only be created during the discussion stage.", ResultError.Conflict);
        }

        var validation = ValidateDescription(request.Description);
        if (validation is not null)
        {
            return Result<ActionItemDto>.Failure(validation);
        }

        if (request.FeedbackItemId.HasValue)
        {
            var feedbackExists = await db.FeedbackItems
                .AsNoTracking()
                .AnyAsync(f => f.Id == request.FeedbackItemId.Value && f.RetrospectiveId == retrospectiveId, cancellationToken);
            if (!feedbackExists)
            {
                return Result<ActionItemDto>.Failure("Referenced feedback was not found.", ResultError.NotFound);
            }
        }

        RetrospectiveParticipant? assignedTo = null;
        if (request.AssignedToParticipantId.HasValue)
        {
            assignedTo = await db.Participants
                .AsNoTracking()
                .SingleOrDefaultAsync(p => p.Id == request.AssignedToParticipantId.Value && p.RetrospectiveId == retrospectiveId, cancellationToken);
            if (assignedTo is null)
            {
                return Result<ActionItemDto>.Failure("Assigned participant was not found.", ResultError.NotFound);
            }
        }

        var action = new ActionItem(
            retrospectiveId,
            request.Description,
            request.FeedbackItemId,
            request.AssignedToParticipantId,
            request.DueDate);
        await db.ActionItems.AddAsync(action, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        var dto = BuildDto(action, assignedTo);
        await notifier.NotifyAsync(retrospectiveId, RetrospectiveEventType.ActionItemCreated, dto, cancellationToken);
        return Result<ActionItemDto>.Success(dto);
    }

    public async Task<Result<ActionItemDto>> UpdateAsync(
        CallerContext caller,
        Guid actionId,
        UpdateActionItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var action = await db.ActionItems
            .Include(a => a.Retrospective)
            .SingleOrDefaultAsync(a => a.Id == actionId, cancellationToken);
        if (action is null)
        {
            return Result<ActionItemDto>.Failure("Action item not found.", ResultError.NotFound);
        }

        if (!await accessService.IsFacilitatorAsync(caller, action.Retrospective, cancellationToken))
        {
            return Result<ActionItemDto>.Failure("Only the facilitator can update action items.", ResultError.Forbidden);
        }

        if (action.Retrospective.Status != RetrospectiveStatus.Discussing)
        {
            return Result<ActionItemDto>.Failure("Action items can only be changed during the discussion stage.", ResultError.Conflict);
        }

        var validation = ValidateDescription(request.Description);
        if (validation is not null)
        {
            return Result<ActionItemDto>.Failure(validation);
        }

        if (!Enum.IsDefined(request.Status))
        {
            return Result<ActionItemDto>.Failure("A valid action item status is required.");
        }

        RetrospectiveParticipant? assignedTo = null;
        if (request.AssignedToParticipantId.HasValue)
        {
            assignedTo = await db.Participants
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    p => p.Id == request.AssignedToParticipantId.Value && p.RetrospectiveId == action.RetrospectiveId,
                    cancellationToken);
            if (assignedTo is null)
            {
                return Result<ActionItemDto>.Failure("Assigned participant was not found.", ResultError.NotFound);
            }
        }

        action.Update(request.Description, request.AssignedToParticipantId, request.DueDate, request.Status);
        await db.SaveChangesAsync(cancellationToken);

        var dto = BuildDto(action, assignedTo);
        await notifier.NotifyAsync(action.RetrospectiveId, RetrospectiveEventType.ActionItemUpdated, dto, cancellationToken);
        return Result<ActionItemDto>.Success(dto);
    }

    public async Task<Result<bool>> DeleteAsync(CallerContext caller, Guid actionId, CancellationToken cancellationToken = default)
    {
        var action = await db.ActionItems
            .Include(a => a.Retrospective)
            .SingleOrDefaultAsync(a => a.Id == actionId, cancellationToken);
        if (action is null)
        {
            return Result<bool>.Failure("Action item not found.", ResultError.NotFound);
        }

        if (!await accessService.IsFacilitatorAsync(caller, action.Retrospective, cancellationToken))
        {
            return Result<bool>.Failure("Only the facilitator can delete action items.", ResultError.Forbidden);
        }

        if (action.Retrospective.Status != RetrospectiveStatus.Discussing)
        {
            return Result<bool>.Failure("Action items can only be deleted during the discussion stage.", ResultError.Conflict);
        }

        var retrospectiveId = action.RetrospectiveId;
        db.ActionItems.Remove(action);
        await db.SaveChangesAsync(cancellationToken);

        await notifier.NotifyAsync(
            retrospectiveId,
            RetrospectiveEventType.ActionItemDeleted,
            new ActionItemDeletedEvent { ActionItemId = actionId, RetrospectiveId = retrospectiveId },
            cancellationToken);

        return Result<bool>.Success(true);
    }

    private static ActionItemDto BuildDto(ActionItem action, RetrospectiveParticipant? assignedTo) => new()
    {
        Id = action.Id,
        RetrospectiveId = action.RetrospectiveId,
        FeedbackItemId = action.FeedbackItemId,
        Description = action.Description,
        AssignedToParticipantId = action.AssignedToParticipantId,
        AssignedToDisplayName = assignedTo?.PublicDisplayName(),
        DueDate = action.DueDate,
        Status = action.Status,
        CreatedAt = action.CreatedAt,
        UpdatedAt = action.UpdatedAt
    };

    private static string? ValidateDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return "Action item description is required.";
        }

        return description.Trim().Length > MaxDescriptionLength
            ? $"Action item description must be {MaxDescriptionLength} characters or fewer."
            : null;
    }
}
