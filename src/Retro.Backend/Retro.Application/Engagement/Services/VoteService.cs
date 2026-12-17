using Microsoft.EntityFrameworkCore;
using Retro.Application.Common;
using Retro.Application.Engagement.Interfaces;
using Retro.Application.Observability.Interfaces;
using Retro.Application.Realtime.Dtos;
using Retro.Application.Realtime.Interfaces;
using Retro.Application.Retrospectives.Interfaces;
using Retro.Domain.Engagement.Entities;
using Retro.Domain.Retrospectives.Enums;

namespace Retro.Application.Engagement.Services;

public sealed class VoteService(
    IRetroDbContext db,
    IRetrospectiveAccessPolicy accessPolicy,
    IRetrospectiveNotifier notifier,
    IRetroMetrics metrics) : IVoteService
{
    public async Task<Result<int>> AddAsync(CallerContext caller, Guid feedbackId, CancellationToken cancellationToken = default)
    {
        var item = await db.FeedbackItems
            .SingleOrDefaultAsync(f => f.Id == feedbackId, cancellationToken);
        if (item is null)
        {
            return Result<int>.Failure("Feedback not found.", ResultError.NotFound);
        }

        var participantResult = await accessPolicy.RequireParticipantAsync(caller, item.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<int>.Failure(participantResult.Message, participantResult.Error);
        }

        var accessContext = participantResult.Data!;
        if (accessContext.Status != RetrospectiveStatus.Discussing)
        {
            return Result<int>.Failure("Voting is available during the discussion stage.", ResultError.Conflict);
        }

        var participantId = accessContext.ParticipantId!.Value;
        var existing = await db.Votes
            .AsNoTracking()
            .AnyAsync(v => v.FeedbackItemId == feedbackId && v.ParticipantId == participantId, cancellationToken);
        if (existing)
        {
            return Result<int>.Failure("You have already voted on this feedback.", ResultError.Conflict);
        }

        var votesUsed = await db.Votes
            .AsNoTracking()
            .CountAsync(
                v => v.ParticipantId == participantId && v.FeedbackItem.RetrospectiveId == item.RetrospectiveId,
                cancellationToken);
        if (votesUsed >= accessContext.VotesPerParticipant)
        {
            return Result<int>.Failure("You have used all your votes for this retrospective.", ResultError.Conflict);
        }

        var vote = new Vote(feedbackId, participantId);
        await db.Votes.AddAsync(vote, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        var voteCount = await db.Votes.CountAsync(v => v.FeedbackItemId == feedbackId, cancellationToken);
        await notifier.VoteAddedAsync(
            item.RetrospectiveId,
            new VoteChangedEvent
            {
                FeedbackItemId = feedbackId,
                ParticipantId = participantId,
                VoteCount = voteCount
            },
            cancellationToken);
        metrics.VoteAdded();

        return Result<int>.Success(voteCount);
    }

    public async Task<Result<int>> RemoveAsync(CallerContext caller, Guid feedbackId, CancellationToken cancellationToken = default)
    {
        var item = await db.FeedbackItems
            .SingleOrDefaultAsync(f => f.Id == feedbackId, cancellationToken);
        if (item is null)
        {
            return Result<int>.Failure("Feedback not found.", ResultError.NotFound);
        }

        var participantResult = await accessPolicy.RequireParticipantAsync(caller, item.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<int>.Failure(participantResult.Message, participantResult.Error);
        }

        var accessContext = participantResult.Data!;
        if (accessContext.Status != RetrospectiveStatus.Discussing)
        {
            return Result<int>.Failure("Voting is available during the discussion stage.", ResultError.Conflict);
        }

        var participantId = accessContext.ParticipantId!.Value;
        var vote = await db.Votes
            .SingleOrDefaultAsync(v => v.FeedbackItemId == feedbackId && v.ParticipantId == participantId, cancellationToken);
        if (vote is null)
        {
            return Result<int>.Failure("Vote not found.", ResultError.NotFound);
        }

        db.Votes.Remove(vote);
        await db.SaveChangesAsync(cancellationToken);

        var voteCount = await db.Votes.CountAsync(v => v.FeedbackItemId == feedbackId, cancellationToken);
        await notifier.VoteRemovedAsync(
            item.RetrospectiveId,
            new VoteChangedEvent
            {
                FeedbackItemId = feedbackId,
                ParticipantId = participantId,
                VoteCount = voteCount
            },
            cancellationToken);
        metrics.VoteRemoved();

        return Result<int>.Success(voteCount);
    }
}
