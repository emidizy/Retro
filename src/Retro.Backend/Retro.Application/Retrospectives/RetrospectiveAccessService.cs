using Microsoft.EntityFrameworkCore;
using Retro.Application.Common;
using Retro.Domain.Entities;

namespace Retro.Application.Retrospectives;

public interface IRetrospectiveAccessService
{
    Task<Result<Retrospective>> GetAccessibleAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default);

    Task<Result<RetrospectiveParticipant>> RequireParticipantAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default);

    Task<bool> IsFacilitatorAsync(
        CallerContext caller,
        Retrospective retrospective,
        CancellationToken cancellationToken = default);

    Task<bool> IsWorkspaceMemberAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);
}

public sealed class RetrospectiveAccessService(IRetroDbContext db) : IRetrospectiveAccessService
{
    public async Task<Result<Retrospective>> GetAccessibleAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        var retrospective = await db.Retrospectives
            .AsNoTracking()
            .Include(r => r.Team)
            .ThenInclude(t => t.Workspace)
            .Include(r => r.CreatedBy)
            .SingleOrDefaultAsync(r => r.Id == retrospectiveId, cancellationToken);
        if (retrospective is null)
        {
            return Result<Retrospective>.Failure("Retrospective not found.", ResultError.NotFound);
        }

        if (caller.IsParticipantOf(retrospectiveId))
        {
            var participantExists = await db.Participants
                .AsNoTracking()
                .AnyAsync(p => p.Id == caller.ParticipantId && p.RetrospectiveId == retrospectiveId, cancellationToken);
            if (participantExists)
            {
                return Result<Retrospective>.Success(retrospective);
            }
        }

        if (caller.UserId.HasValue)
        {
            var isMember = await db.WorkspaceMembers
                .AsNoTracking()
                .AnyAsync(m => m.WorkspaceId == retrospective.Team.WorkspaceId && m.UserId == caller.UserId, cancellationToken);
            if (isMember)
            {
                return Result<Retrospective>.Success(retrospective);
            }
        }

        return Result<Retrospective>.Failure("You do not have access to this retrospective.", ResultError.Forbidden);
    }

    public async Task<Result<RetrospectiveParticipant>> RequireParticipantAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        if (!caller.IsParticipantOf(retrospectiveId))
        {
            return Result<RetrospectiveParticipant>.Failure("A participant session is required for this action.", ResultError.Forbidden);
        }

        var participant = await db.Participants
            .AsNoTracking()
            .SingleOrDefaultAsync(p => p.Id == caller.ParticipantId && p.RetrospectiveId == retrospectiveId, cancellationToken);
        return participant is null
            ? Result<RetrospectiveParticipant>.Failure("Participant session not found.", ResultError.Forbidden)
            : Result<RetrospectiveParticipant>.Success(participant);
    }

    public Task<bool> IsFacilitatorAsync(
        CallerContext caller,
        Retrospective retrospective,
        CancellationToken cancellationToken = default)
    {
        if (!caller.UserId.HasValue)
        {
            return Task.FromResult(false);
        }

        return Task.FromResult(caller.UserId.Value == retrospective.CreatedByUserId);
    }

    public Task<bool> IsWorkspaceMemberAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
        => db.WorkspaceMembers
            .AsNoTracking()
            .AnyAsync(m => m.WorkspaceId == workspaceId && m.UserId == userId, cancellationToken);
}
