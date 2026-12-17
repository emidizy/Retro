using Microsoft.EntityFrameworkCore;
using Retro.Application.Common;
using Retro.Application.Dtos.Feedback;
using Retro.Application.Dtos.Realtime;
using Retro.Application.Mappings;
using Retro.Application.Retrospectives;
using Retro.Domain.Entities;
using Retro.Domain.Enums;

namespace Retro.Application.Feedback;

public interface IFeedbackService
{
    Task<Result<List<FeedbackDto>>> GetFeedbackAsync(CallerContext caller, Guid retrospectiveId, CancellationToken cancellationToken = default);

    Task<Result<FeedbackDto>> CreateAsync(CallerContext caller, Guid retrospectiveId, CreateFeedbackRequest request, CancellationToken cancellationToken = default);

    Task<Result<FeedbackDto>> UpdateAsync(CallerContext caller, Guid feedbackId, UpdateFeedbackRequest request, CancellationToken cancellationToken = default);

    Task<Result<bool>> DeleteAsync(CallerContext caller, Guid feedbackId, CancellationToken cancellationToken = default);

    Task<Result<FeedbackDto>> MoveAsync(CallerContext caller, Guid feedbackId, MoveFeedbackRequest request, CancellationToken cancellationToken = default);
}

public sealed class FeedbackService(
    IRetroDbContext db,
    IRetrospectiveAccessService accessService,
    IRetrospectiveNotifier notifier) : IFeedbackService
{
    private const int MaxContentLength = 2000;

    public async Task<Result<List<FeedbackDto>>> GetFeedbackAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        var accessible = await accessService.GetAccessibleAsync(caller, retrospectiveId, cancellationToken);
        if (!accessible.IsSuccess)
        {
            return Result<List<FeedbackDto>>.Failure(accessible.Message, accessible.Error);
        }

        var callerParticipantId = caller.IsParticipantOf(retrospectiveId) ? caller.ParticipantId : null;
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
        var participantResult = await accessService.RequireParticipantAsync(caller, retrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<FeedbackDto>.Failure(participantResult.Message, participantResult.Error);
        }

        var validation = ValidateContent(request.Content);
        if (validation is not null)
        {
            return Result<FeedbackDto>.Failure(validation);
        }

        if (!Enum.IsDefined(request.Category))
        {
            return Result<FeedbackDto>.Failure("A valid feedback category is required.");
        }

        var retrospective = await db.Retrospectives.AsNoTracking().SingleAsync(r => r.Id == retrospectiveId, cancellationToken);
        if (retrospective.Status is not (RetrospectiveStatus.Collecting or RetrospectiveStatus.Discussing))
        {
            return Result<FeedbackDto>.Failure("Feedback can only be submitted while the retrospective is active.", ResultError.Conflict);
        }

        if (retrospective.IsFeedbackLocked)
        {
            return Result<FeedbackDto>.Failure("Feedback submissions are locked.", ResultError.Conflict);
        }

        var participant = participantResult.Data!;
        var normalized = request.Content.Trim().ToLower();
        var duplicate = await db.FeedbackItems
            .AsNoTracking()
            .AnyAsync(f =>
                f.RetrospectiveId == retrospectiveId &&
                f.ParticipantId == participant.Id &&
                f.Content.ToLower() == normalized,
                cancellationToken);
        if (duplicate)
        {
            return Result<FeedbackDto>.Failure("This feedback has already been submitted.", ResultError.Conflict);
        }

        var isAnonymous = request.IsAnonymous || participant.IsAnonymous;
        var item = new FeedbackItem(retrospectiveId, participant.Id, request.Content, request.Category, isAnonymous);
        await db.FeedbackItems.AddAsync(item, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        var saved = await LoadFeedbackAsync(item.Id, cancellationToken);
        if (saved is null)
        {
            return Result<FeedbackDto>.Failure("Feedback could not be loaded after saving.");
        }

        await notifier.NotifyAsync(
            retrospectiveId,
            RetrospectiveEventType.FeedbackCreated,
            saved.ToDto(null),
            cancellationToken);

        return Result<FeedbackDto>.Success(saved.ToDto(participant.Id));
    }

    public async Task<Result<FeedbackDto>> UpdateAsync(
        CallerContext caller,
        Guid feedbackId,
        UpdateFeedbackRequest request,
        CancellationToken cancellationToken = default)
    {
        var item = await db.FeedbackItems
            .Include(f => f.Retrospective)
            .Include(f => f.Participant)
            .Include(f => f.Reactions)
            .Include(f => f.Votes)
            .SingleOrDefaultAsync(f => f.Id == feedbackId, cancellationToken);
        if (item is null)
        {
            return Result<FeedbackDto>.Failure("Feedback not found.", ResultError.NotFound);
        }

        var participantResult = await accessService.RequireParticipantAsync(caller, item.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<FeedbackDto>.Failure(participantResult.Message, participantResult.Error);
        }

        var participant = participantResult.Data!;
        if (item.ParticipantId != participant.Id)
        {
            return Result<FeedbackDto>.Failure("Only the author can edit this feedback.", ResultError.Forbidden);
        }

        if (item.Retrospective.Status is not (RetrospectiveStatus.Collecting or RetrospectiveStatus.Discussing))
        {
            return Result<FeedbackDto>.Failure("Feedback can only be edited while the retrospective is active.", ResultError.Conflict);
        }

        var validation = ValidateContent(request.Content);
        if (validation is not null)
        {
            return Result<FeedbackDto>.Failure(validation);
        }

        item.Edit(request.Content, request.IsAnonymous || participant.IsAnonymous);
        await db.SaveChangesAsync(cancellationToken);

        var response = item.ToDto(participant.Id);
        await notifier.NotifyAsync(
            item.RetrospectiveId,
            RetrospectiveEventType.FeedbackUpdated,
            item.ToDto(null),
            cancellationToken);

        return Result<FeedbackDto>.Success(response);
    }

    public async Task<Result<bool>> DeleteAsync(CallerContext caller, Guid feedbackId, CancellationToken cancellationToken = default)
    {
        var item = await db.FeedbackItems
            .Include(f => f.Retrospective)
            .SingleOrDefaultAsync(f => f.Id == feedbackId, cancellationToken);
        if (item is null)
        {
            return Result<bool>.Failure("Feedback not found.", ResultError.NotFound);
        }

        var participantResult = await accessService.RequireParticipantAsync(caller, item.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<bool>.Failure(participantResult.Message, participantResult.Error);
        }

        var participant = participantResult.Data!;
        var isAuthor = item.ParticipantId == participant.Id;
        var isFacilitator = caller.UserId.HasValue && caller.UserId.Value == item.Retrospective.CreatedByUserId;
        if (!isAuthor && !isFacilitator)
        {
            return Result<bool>.Failure("You cannot delete this feedback.", ResultError.Forbidden);
        }

        if (item.Retrospective.Status is not (RetrospectiveStatus.Collecting or RetrospectiveStatus.Discussing))
        {
            return Result<bool>.Failure("Feedback can only be deleted while the retrospective is active.", ResultError.Conflict);
        }

        var retrospectiveId = item.RetrospectiveId;
        db.FeedbackItems.Remove(item);
        await db.SaveChangesAsync(cancellationToken);

        await notifier.NotifyAsync(
            retrospectiveId,
            RetrospectiveEventType.FeedbackDeleted,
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
            .Include(f => f.Retrospective)
            .Include(f => f.Participant)
            .Include(f => f.Reactions)
            .Include(f => f.Votes)
            .SingleOrDefaultAsync(f => f.Id == feedbackId, cancellationToken);
        if (item is null)
        {
            return Result<FeedbackDto>.Failure("Feedback not found.", ResultError.NotFound);
        }

        var participantResult = await accessService.RequireParticipantAsync(caller, item.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<FeedbackDto>.Failure(participantResult.Message, participantResult.Error);
        }

        if (item.Retrospective.Status != RetrospectiveStatus.Discussing)
        {
            return Result<FeedbackDto>.Failure("Feedback can only be moved during the discussion stage.", ResultError.Conflict);
        }

        if (!request.Category.HasValue && !request.GroupId.HasValue && !request.RemoveFromGroup)
        {
            return Result<FeedbackDto>.Failure("Specify a category or group to move the feedback to.");
        }

        if (request.Category.HasValue)
        {
            if (!Enum.IsDefined(request.Category.Value))
            {
                return Result<FeedbackDto>.Failure("A valid feedback category is required.");
            }

            item.MoveToCategory(request.Category.Value);
        }

        if (request.RemoveFromGroup)
        {
            item.AssignGroup(null);
        }
        else if (request.GroupId.HasValue)
        {
            var groupExists = await db.FeedbackGroups
                .AsNoTracking()
                .AnyAsync(g => g.Id == request.GroupId.Value && g.RetrospectiveId == item.RetrospectiveId, cancellationToken);
            if (!groupExists)
            {
                return Result<FeedbackDto>.Failure("Group not found.", ResultError.NotFound);
            }

            item.AssignGroup(request.GroupId.Value);
        }

        await db.SaveChangesAsync(cancellationToken);
        var response = item.ToDto(participantResult.Data!.Id);
        await notifier.NotifyAsync(
            item.RetrospectiveId,
            RetrospectiveEventType.FeedbackMoved,
            item.ToDto(null),
            cancellationToken);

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
