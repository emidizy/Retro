using Microsoft.EntityFrameworkCore;
using Retro.Application.Common;
using Retro.Application.Feedback.Dtos;
using Retro.Application.Feedback.Interfaces;
using Retro.Application.Feedback.Mappings;
using Retro.Application.Observability.Interfaces;
using Retro.Application.Realtime.Dtos;
using Retro.Application.Realtime.Interfaces;
using Retro.Application.Retrospectives.Interfaces;
using Retro.Domain.Feedback.Entities;
using Retro.Domain.Retrospectives.Enums;

namespace Retro.Application.Feedback.Services;

public sealed class FeedbackService(
    IRetroDbContext db,
    IRetrospectiveAccessPolicy accessPolicy,
    IRetrospectiveNotifier notifier,
    IRetroMetrics metrics) : IFeedbackService
{
    private const int MaxContentLength = 2000;

    public async Task<Result<List<FeedbackDto>>> GetFeedbackAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        var accessible = await accessPolicy.GetAccessibleAsync(caller, retrospectiveId, cancellationToken);
        if (!accessible.IsSuccess)
        {
            return Result<List<FeedbackDto>>.Failure(accessible.Message, accessible.Error);
        }

        var callerParticipantId = accessible.Data!.ParticipantId;
        var items = await db.FeedbackItems
            .AsNoTracking()
            .WithDetails()
            .Where(f => f.RetrospectiveId == retrospectiveId)
            .OrderBy(f => f.CreatedAt)
            .ToListAsync(cancellationToken);

        return Result<List<FeedbackDto>>.Success(items.Select(f => f.ToDto(callerParticipantId)).ToList());
    }

    public async Task<Result<FeedbackDto>> CreateAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CreateFeedbackRequest request,
        CancellationToken cancellationToken = default)
    {
        var participantResult = await accessPolicy.RequireParticipantAsync(caller, retrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<FeedbackDto>.Failure(participantResult.Message, participantResult.Error);
        }

        var accessContext = participantResult.Data!;
        var validation = ValidateContent(request.Content);
        if (validation is not null)
        {
            return Result<FeedbackDto>.Failure(validation);
        }

        var columnExists = await db.RetrospectiveColumns
            .AsNoTracking()
            .AnyAsync(c => c.Id == request.ColumnId && c.RetrospectiveId == retrospectiveId, cancellationToken);
        if (!columnExists)
        {
            return Result<FeedbackDto>.Failure("A valid tab for this retrospective is required.");
        }

        if (accessContext.Status is not (RetrospectiveStatus.Collecting or RetrospectiveStatus.Discussing))
        {
            return Result<FeedbackDto>.Failure("Feedback can only be submitted while the retrospective is active.", ResultError.Conflict);
        }

        if (accessContext.IsFeedbackLocked)
        {
            return Result<FeedbackDto>.Failure("Feedback submissions are locked.", ResultError.Conflict);
        }

        var participantId = accessContext.ParticipantId!.Value;
        var normalized = request.Content.Trim().ToLower();
        var duplicate = await db.FeedbackItems
            .AsNoTracking()
            .AnyAsync(f =>
                f.RetrospectiveId == retrospectiveId &&
                f.ParticipantId == participantId &&
                f.Content.ToLower() == normalized,
                cancellationToken);
        if (duplicate)
        {
            return Result<FeedbackDto>.Failure("This feedback has already been submitted.", ResultError.Conflict);
        }

        var isAnonymous = request.IsAnonymous || accessContext.IsParticipantAnonymous;
        var item = new FeedbackItem(
            retrospectiveId,
            participantId,
            request.Content,
            request.ColumnId,
            isAnonymous,
            request.IsPrivate);
        await db.FeedbackItems.AddAsync(item, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        metrics.FeedbackCreated(isAnonymous);

        var saved = await LoadFeedbackAsync(item.Id, cancellationToken);
        if (saved is null)
        {
            return Result<FeedbackDto>.Failure("Feedback could not be loaded after saving.");
        }

        await notifier.FeedbackCreatedAsync(retrospectiveId, saved.ToDto(null), cancellationToken);

        return Result<FeedbackDto>.Success(saved.ToDto(participantId));
    }

    public async Task<Result<FeedbackDto>> UpdateAsync(
        CallerContext caller,
        Guid feedbackId,
        UpdateFeedbackRequest request,
        CancellationToken cancellationToken = default)
    {
        var item = await db.FeedbackItems
            .Include(f => f.Participant)
            .Include(f => f.Reactions)
            .Include(f => f.Votes)
            .SingleOrDefaultAsync(f => f.Id == feedbackId, cancellationToken);
        if (item is null)
        {
            return Result<FeedbackDto>.Failure("Feedback not found.", ResultError.NotFound);
        }

        var participantResult = await accessPolicy.RequireParticipantAsync(caller, item.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<FeedbackDto>.Failure(participantResult.Message, participantResult.Error);
        }

        var accessContext = participantResult.Data!;
        if (item.ParticipantId != accessContext.ParticipantId)
        {
            return Result<FeedbackDto>.Failure("Only the author can edit this feedback.", ResultError.Forbidden);
        }

        if (accessContext.Status is not (RetrospectiveStatus.Collecting or RetrospectiveStatus.Discussing))
        {
            return Result<FeedbackDto>.Failure("Feedback can only be edited while the retrospective is active.", ResultError.Conflict);
        }

        var validation = ValidateContent(request.Content);
        if (validation is not null)
        {
            return Result<FeedbackDto>.Failure(validation);
        }

        item.Edit(request.Content, request.IsAnonymous || accessContext.IsParticipantAnonymous);
        await db.SaveChangesAsync(cancellationToken);
        metrics.FeedbackUpdated();

        var response = item.ToDto(accessContext.ParticipantId);
        await notifier.FeedbackUpdatedAsync(item.RetrospectiveId, item.ToDto(null), cancellationToken);

        return Result<FeedbackDto>.Success(response);
    }

    public async Task<Result<bool>> DeleteAsync(CallerContext caller, Guid feedbackId, CancellationToken cancellationToken = default)
    {
        var item = await db.FeedbackItems
            .SingleOrDefaultAsync(f => f.Id == feedbackId, cancellationToken);
        if (item is null)
        {
            return Result<bool>.Failure("Feedback not found.", ResultError.NotFound);
        }

        var participantResult = await accessPolicy.RequireParticipantAsync(caller, item.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<bool>.Failure(participantResult.Message, participantResult.Error);
        }

        var accessContext = participantResult.Data!;
        var isAuthor = item.ParticipantId == accessContext.ParticipantId;
        if (!isAuthor && !accessContext.IsFacilitator)
        {
            return Result<bool>.Failure("You cannot delete this feedback.", ResultError.Forbidden);
        }

        if (accessContext.Status is not (RetrospectiveStatus.Collecting or RetrospectiveStatus.Discussing))
        {
            return Result<bool>.Failure("Feedback can only be deleted while the retrospective is active.", ResultError.Conflict);
        }

        var retrospectiveId = item.RetrospectiveId;
        db.FeedbackItems.Remove(item);
        await db.SaveChangesAsync(cancellationToken);
        metrics.FeedbackDeleted();

        await notifier.FeedbackDeletedAsync(
            retrospectiveId,
            new FeedbackDeletedEvent { FeedbackItemId = feedbackId, RetrospectiveId = retrospectiveId },
            cancellationToken);

        return Result<bool>.Success(true);
    }

    public async Task<Result<FeedbackDto>> MoveAsync(
        CallerContext caller,
        Guid feedbackId,
        MoveFeedbackRequest request,
        CancellationToken cancellationToken = default)
    {
        var item = await db.FeedbackItems
            .Include(f => f.Participant)
            .Include(f => f.Reactions)
            .Include(f => f.Votes)
            .Include(f => f.Group)
            .SingleOrDefaultAsync(f => f.Id == feedbackId, cancellationToken);
        if (item is null)
        {
            return Result<FeedbackDto>.Failure("Feedback not found.", ResultError.NotFound);
        }

        var participantResult = await accessPolicy.RequireParticipantAsync(caller, item.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<FeedbackDto>.Failure(participantResult.Message, participantResult.Error);
        }

        var accessContext = participantResult.Data!;
        if (accessContext.Status != RetrospectiveStatus.Discussing)
        {
            return Result<FeedbackDto>.Failure("Feedback can only be moved during the discussion stage.", ResultError.Conflict);
        }

        if (!request.ColumnId.HasValue && !request.GroupId.HasValue && !request.RemoveFromGroup)
        {
            return Result<FeedbackDto>.Failure("Specify a tab or group to move the feedback to.");
        }

        if (request.GroupId.HasValue && request.RemoveFromGroup)
        {
            return Result<FeedbackDto>.Failure("Choose a group or remove the card from its group, not both.");
        }

        if (request.ColumnId.HasValue)
        {
            var columnExists = await db.RetrospectiveColumns
                .AsNoTracking()
                .AnyAsync(c => c.Id == request.ColumnId.Value && c.RetrospectiveId == item.RetrospectiveId, cancellationToken);
            if (!columnExists)
            {
                return Result<FeedbackDto>.Failure("Tab not found.", ResultError.NotFound);
            }
        }

        var previousGroupId = item.GroupId;
        if (request.GroupId.HasValue)
        {
            var group = await db.FeedbackGroups
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    g => g.Id == request.GroupId.Value && g.RetrospectiveId == item.RetrospectiveId,
                    cancellationToken);
            if (group is null)
            {
                return Result<FeedbackDto>.Failure("Group not found.", ResultError.NotFound);
            }

            if (request.ColumnId.HasValue && request.ColumnId.Value != group.ColumnId)
            {
                return Result<FeedbackDto>.Failure("A group can only be used in its own tab.");
            }

            if (item.ColumnId != group.ColumnId)
            {
                item.MoveToColumn(group.ColumnId);
            }

            item.AssignGroup(group.Id);
        }
        else if (request.RemoveFromGroup)
        {
            if (request.ColumnId.HasValue && item.ColumnId != request.ColumnId.Value)
            {
                item.MoveToColumn(request.ColumnId.Value);
            }

            item.AssignGroup(null);
        }
        else if (request.ColumnId.HasValue && item.ColumnId != request.ColumnId.Value)
        {
            item.MoveToColumn(request.ColumnId.Value);
            if (item.GroupId.HasValue)
            {
                item.AssignGroup(null);
            }
        }

        FeedbackItem? remainingItem = null;
        Guid? dissolvedGroupId = null;
        if (previousGroupId.HasValue && item.GroupId != previousGroupId)
        {
            var remainingMembers = await db.FeedbackItems
                .WithDetails()
                .Where(f => f.GroupId == previousGroupId.Value && f.Id != item.Id)
                .ToListAsync(cancellationToken);
            if (remainingMembers.Count <= 1)
            {
                if (remainingMembers.Count == 1)
                {
                    remainingItem = remainingMembers[0];
                    remainingItem.AssignGroup(null);
                }

                var previousGroup = await db.FeedbackGroups
                    .SingleOrDefaultAsync(g => g.Id == previousGroupId.Value, cancellationToken);
                if (previousGroup is not null)
                {
                    db.FeedbackGroups.Remove(previousGroup);
                    dissolvedGroupId = previousGroup.Id;
                }
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        metrics.FeedbackMoved();
        var response = item.ToDto(accessContext.ParticipantId);
        if (dissolvedGroupId.HasValue)
        {
            metrics.FeedbackGroupDeleted();
            await notifier.FeedbackGroupDeletedAsync(
                item.RetrospectiveId,
                new FeedbackGroupDeletedEvent
                {
                    FeedbackGroupId = dissolvedGroupId.Value,
                    RetrospectiveId = item.RetrospectiveId
                },
                cancellationToken);
        }

        await notifier.FeedbackMovedAsync(item.RetrospectiveId, item.ToDto(null), cancellationToken);
        if (remainingItem is not null)
        {
            await notifier.FeedbackMovedAsync(item.RetrospectiveId, remainingItem.ToDto(null), cancellationToken);
        }

        return Result<FeedbackDto>.Success(response);
    }

    public async Task<Result<FeedbackDto>> SetPrivacyAsync(
        CallerContext caller,
        Guid feedbackId,
        SetFeedbackPrivacyRequest request,
        CancellationToken cancellationToken = default)
    {
        var item = await db.FeedbackItems
            .Include(f => f.Participant)
            .Include(f => f.Reactions)
            .Include(f => f.Votes)
            .SingleOrDefaultAsync(f => f.Id == feedbackId, cancellationToken);
        if (item is null)
        {
            return Result<FeedbackDto>.Failure("Feedback not found.", ResultError.NotFound);
        }

        var participantResult = await accessPolicy.RequireParticipantAsync(caller, item.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<FeedbackDto>.Failure(participantResult.Message, participantResult.Error);
        }

        var accessContext = participantResult.Data!;
        if (item.ParticipantId != accessContext.ParticipantId)
        {
            return Result<FeedbackDto>.Failure("Only the author can change feedback privacy.", ResultError.Forbidden);
        }

        if (accessContext.Status is not (RetrospectiveStatus.Collecting or RetrospectiveStatus.Discussing))
        {
            return Result<FeedbackDto>.Failure("Feedback privacy can only be changed while the retrospective is active.", ResultError.Conflict);
        }

        if (item.IsPrivate != request.IsPrivate)
        {
            item.SetPrivate(request.IsPrivate);
            await db.SaveChangesAsync(cancellationToken);
            metrics.FeedbackUpdated();
        }

        var response = item.ToDto(accessContext.ParticipantId);
        await notifier.FeedbackUpdatedAsync(item.RetrospectiveId, item.ToDto(null), cancellationToken);
        return Result<FeedbackDto>.Success(response);
    }

    private Task<FeedbackItem?> LoadFeedbackAsync(Guid feedbackId, CancellationToken cancellationToken)
        => db.FeedbackItems
            .AsNoTracking()
            .WithDetails()
            .SingleOrDefaultAsync(f => f.Id == feedbackId, cancellationToken);

    private static string? ValidateContent(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return "Feedback content is required.";
        }

        return content.Trim().Length > MaxContentLength
            ? $"Feedback content must be {MaxContentLength} characters or fewer."
            : null;
    }
}

public static class FeedbackQueryExtensions
{
    public static IQueryable<FeedbackItem> WithDetails(this IQueryable<FeedbackItem> query)
        => query
            .Include(f => f.Participant)
            .Include(f => f.Reactions)
            .Include(f => f.Votes);
}
