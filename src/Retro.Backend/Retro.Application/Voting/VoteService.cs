using Microsoft.EntityFrameworkCore;
using Retro.Application.Common;
using Retro.Application.Dtos.Realtime;
using Retro.Application.Retrospectives;
using Retro.Domain.Entities;
using Retro.Domain.Enums;

namespace Retro.Application.Voting;

public interface IVoteService
{
    Task<Result<int>> AddAsync(CallerContext caller, Guid feedbackId, CancellationToken cancellationToken = default);

    Task<Result<int>> RemoveAsync(CallerContext caller, Guid feedbackId, CancellationToken cancellationToken = default);
}

public sealed class VoteService(
    IRetroDbContext db,
    IRetrospectiveAccessService accessService,
    IRetrospectiveNotifier notifier) : IVoteService
{
    public async Task<Result<int>> AddAsync(CallerContext caller, Guid feedbackId, CancellationToken cancellationToken = default)
    {
        var item = await db.FeedbackItems
            .Include(f => f.Retrospective)
            .SingleOrDefaultAsync(f => f.Id == feedbackId, cancellationToken);
        if (item is null)
        {
            return Result<int>.Failure("Feedback not found.", ResultError.NotFound);
        }

        var participantResult = await accessService.RequireParticipantAsync(caller, item.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<int>.Failure(participantResult.Message, participantResult.Error);
        }

        if (item.Retrospective.Status != RetrospectiveStatus.Discussing)
        {
            return Result<int>.Failure("Voting is available during the discussion stage.", ResultError.Conflict);
        }

        var participantId = participantResult.Data!.Id;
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
        if (votesUsed >= item.Retrospective.VotesPerParticipant)
        {
            return Result<int>.Failure("You have used all your votes for this retrospective.", ResultError.Conflict);
        }

        var vote = new Vote(feedbackId, participantId);
        await db.Votes.AddAsync(vote, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        var voteCount = await db.Votes.CountAsync(v => v.FeedbackItemId == feedbackId, cancellationToken);
        await notifier.NotifyAsync(
            item.RetrospectiveId,
            RetrospectiveEventType.VoteAdded,
            new VoteChangedEvent
            {
                FeedbackItemId = feedbackId,
                ParticipantId = participantId,
                VoteCount = voteCount
            },
            cancellationToken);

        return Result<int>.Success(voteCount);
    }

    public async Task<Result<int>> RemoveAsync(CallerContext caller, Guid feedbackId, CancellationToken cancellationToken = default)
    {
        var item = await db.FeedbackItems
            .Include(f => f.Retrospective)
            .SingleOrDefaultAsync(f => f.Id == feedbackId, cancellationToken);
        if (item is null)
        {
            return Result<int>.Failure("Feedback not found.", ResultError.NotFound);
        }

        var participantResult = await accessService.RequireParticipantAsync(caller, item.RetrospectiveId, cancellationToken);
        if (!participantResult.IsSuccess)
        {
            return Result<int>.Failure(participantResult.Message, participantResult.Error);
        }

        if (item.Retrospective.Status != RetrospectiveStatus.Discussing)
        {
            return Result<int>.Failure("Voting is available during the discussion stage.", ResultError.Conflict);
        }

        var participantId = participantResult.Data!.Id;
        var vote = await db.Votes
            .SingleOrDefaultAsync(v => v.FeedbackItemId == feedbackId && v.ParticipantId == participantId, cancellationToken);
        if (vote is null)
        {
            return Result<int>.Failure("Vote not found.", ResultError.NotFound);
        }

        db.Votes.Remove(vote);
        await db.SaveChangesAsync(cancellationToken);

        var voteCount = await db.Votes.CountAsync(v => v.FeedbackItemId == feedbackId, cancellationToken);
        await notifier.NotifyAsync(
            item.RetrospectiveId,
            RetrospectiveEventType.VoteRemoved,
            new VoteChangedEvent
            {
                FeedbackItemId = feedbackId,
                ParticipantId = participantId,
                VoteCount = voteCount
            },
            cancellationToken);

        return Result<int>.Success(voteCount);
    }
}
