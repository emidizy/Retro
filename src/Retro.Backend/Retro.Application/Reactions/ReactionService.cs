using Microsoft.EntityFrameworkCore;
using Retro.Application.Common;
using Retro.Application.Dtos.Reactions;
using Retro.Application.Dtos.Realtime;
using Retro.Application.Retrospectives;
using Retro.Domain.Entities;
using Retro.Domain.Enums;

namespace Retro.Application.Reactions;

public interface IReactionService
{
    Task<Result<ReactionSummaryDto>> AddAsync(CallerContext caller, Guid feedbackId, AddReactionRequest request, CancellationToken cancellationToken = default);

    Task<Result<ReactionSummaryDto>> RemoveAsync(CallerContext caller, Guid feedbackId, ReactionType reactionType, CancellationToken cancellationToken = default);
}

public sealed class ReactionService(
    IRetroDbContext db,
    IRetrospectiveAccessService accessService,
    IRetrospectiveNotifier notifier) : IReactionService
{
    public async Task<Result<ReactionSummaryDto>> AddAsync(
        CallerContext caller,
        Guid feedbackId,
        AddReactionRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(request.ReactionType))
        {
            return Result<ReactionSummaryDto>.Failure("A valid reaction type is required.");
        }

        var item = await db.FeedbackItems
            .Include(f => f.Retrospective)
            .SingleOrDefaultAsync(f => f.Id == feedbackId, cancellationToken);
        if (item is null)
        {
            return Result<ReactionSummaryDto>.Failure("Feedback not found.", ResultError.NotFound);
        }

        var participantResult = await accessService.RequireParticipantAsync(caller, item.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<ReactionSummaryDto>.Failure(participantResult.Message, participantResult.Error);
        }

        if (item.Retrospective.Status != RetrospectiveStatus.Discussing)
        {
            return Result<ReactionSummaryDto>.Failure("Reactions are available during the discussion stage.", ResultError.Conflict);
        }

        var participantId = participantResult.Data!.Id;
        var existing = await db.Reactions
            .AsNoTracking()
            .AnyAsync(r => r.FeedbackItemId == feedbackId && r.ParticipantId == participantId && r.ReactionType == request.ReactionType, cancellationToken);
        if (existing)
        {
            return Result<ReactionSummaryDto>.Failure("You already reacted with this emoji.", ResultError.Conflict);
        }

        var reaction = new Reaction(feedbackId, participantId, request.ReactionType);
        await db.Reactions.AddAsync(reaction, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        var count = await db.Reactions
            .CountAsync(r => r.FeedbackItemId == feedbackId && r.ReactionType == request.ReactionType, cancellationToken);

        await notifier.NotifyAsync(
            item.RetrospectiveId,
            RetrospectiveEventType.ReactionAdded,
            new ReactionChangedEvent
            {
                FeedbackItemId = feedbackId,
                ParticipantId = participantId,
                ReactionType = request.ReactionType,
                Count = count
            },
            cancellationToken);

        return Result<ReactionSummaryDto>.Success(new ReactionSummaryDto
        {
            ReactionType = request.ReactionType,
            Count = count,
            ReactedByMe = true
        });
    }

    public async Task<Result<ReactionSummaryDto>> RemoveAsync(
        CallerContext caller,
        Guid feedbackId,
        ReactionType reactionType,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(reactionType))
        {
            return Result<ReactionSummaryDto>.Failure("A valid reaction type is required.");
        }

        var item = await db.FeedbackItems
            .Include(f => f.Retrospective)
            .SingleOrDefaultAsync(f => f.Id == feedbackId, cancellationToken);
        if (item is null)
        {
            return Result<ReactionSummaryDto>.Failure("Feedback not found.", ResultError.NotFound);
        }

        var participantResult = await accessService.RequireParticipantAsync(caller, item.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<ReactionSummaryDto>.Failure(participantResult.Message, participantResult.Error);
        }

        if (item.Retrospective.Status != RetrospectiveStatus.Discussing)
        {
            return Result<ReactionSummaryDto>.Failure("Reactions are available during the discussion stage.", ResultError.Conflict);
        }

        var participantId = participantResult.Data!.Id;
        var reaction = await db.Reactions
            .SingleOrDefaultAsync(r => r.FeedbackItemId == feedbackId && r.ParticipantId == participantId && r.ReactionType == reactionType, cancellationToken);
        if (reaction is null)
        {
            return Result<ReactionSummaryDto>.Failure("Reaction not found.", ResultError.NotFound);
        }

        db.Reactions.Remove(reaction);
        await db.SaveChangesAsync(cancellationToken);

        var count = await db.Reactions
            .CountAsync(r => r.FeedbackItemId == feedbackId && r.ReactionType == reactionType, cancellationToken);

        await notifier.NotifyAsync(
            item.RetrospectiveId,
            RetrospectiveEventType.ReactionRemoved,
            new ReactionChangedEvent
            {
                FeedbackItemId = feedbackId,
                ParticipantId = participantId,
                ReactionType = reactionType,
                Count = count
            },
            cancellationToken);

        return Result<ReactionSummaryDto>.Success(new ReactionSummaryDto
        {
            ReactionType = reactionType,
            Count = count,
            ReactedByMe = false
        });
    }
}
