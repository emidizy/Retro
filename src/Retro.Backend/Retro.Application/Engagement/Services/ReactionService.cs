using Microsoft.EntityFrameworkCore;
using Retro.Application.Common;
using Retro.Application.Engagement.Dtos;
using Retro.Application.Engagement.Interfaces;
using Retro.Application.Observability.Interfaces;
using Retro.Application.Realtime.Dtos;
using Retro.Application.Realtime.Interfaces;
using Retro.Application.Retrospectives.Interfaces;
using Retro.Domain.Engagement.Entities;
using Retro.Domain.Engagement.Enums;
using Retro.Domain.Retrospectives.Enums;

namespace Retro.Application.Engagement.Services;

public sealed class ReactionService(
    IRetroDbContext db,
    IRetrospectiveAccessPolicy accessPolicy,
    IRetrospectiveNotifier notifier,
    IRetroMetrics metrics) : IReactionService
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
            .SingleOrDefaultAsync(f => f.Id == feedbackId, cancellationToken);
        if (item is null)
        {
            return Result<ReactionSummaryDto>.Failure("Feedback not found.", ResultError.NotFound);
        }

        var participantResult = await accessPolicy.RequireParticipantAsync(caller, item.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<ReactionSummaryDto>.Failure(participantResult.Message, participantResult.Error);
        }

        var accessContext = participantResult.Data!;
        if (accessContext.Status != RetrospectiveStatus.Discussing)
        {
            return Result<ReactionSummaryDto>.Failure("Reactions are available during the discussion stage.", ResultError.Conflict);
        }

        var participantId = accessContext.ParticipantId!.Value;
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

        await notifier.ReactionAddedAsync(
            item.RetrospectiveId,
            new ReactionChangedEvent
            {
                FeedbackItemId = feedbackId,
                ParticipantId = participantId,
                ReactionType = request.ReactionType,
                Count = count
            },
            cancellationToken);

        metrics.ReactionAdded();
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
            .SingleOrDefaultAsync(f => f.Id == feedbackId, cancellationToken);
        if (item is null)
        {
            return Result<ReactionSummaryDto>.Failure("Feedback not found.", ResultError.NotFound);
        }

        var participantResult = await accessPolicy.RequireParticipantAsync(caller, item.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<ReactionSummaryDto>.Failure(participantResult.Message, participantResult.Error);
        }

        var accessContext = participantResult.Data!;
        if (accessContext.Status != RetrospectiveStatus.Discussing)
        {
            return Result<ReactionSummaryDto>.Failure("Reactions are available during the discussion stage.", ResultError.Conflict);
        }

        var participantId = accessContext.ParticipantId!.Value;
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

        await notifier.ReactionRemovedAsync(
            item.RetrospectiveId,
            new ReactionChangedEvent
            {
                FeedbackItemId = feedbackId,
                ParticipantId = participantId,
                ReactionType = reactionType,
                Count = count
            },
            cancellationToken);

        metrics.ReactionRemoved();
        return Result<ReactionSummaryDto>.Success(new ReactionSummaryDto
        {
            ReactionType = reactionType,
            Count = count,
            ReactedByMe = false
        });
    }
}
