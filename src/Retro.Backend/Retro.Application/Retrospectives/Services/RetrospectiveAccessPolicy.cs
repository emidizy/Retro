using Microsoft.EntityFrameworkCore;
using Retro.Application.Common;
using Retro.Application.Retrospectives.Interfaces;
using Retro.Application.Retrospectives.Models;
using Retro.Domain.Retrospectives.Enums;
using Retro.Domain.Workspaces.Enums;

namespace Retro.Application.Retrospectives.Services;

public sealed class RetrospectiveAccessPolicy(IRetroDbContext db) : IRetrospectiveAccessPolicy
{
    public async Task<Result<RetrospectiveAccessContext>> GetAccessibleAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        var retrospective = await LoadRetrospectiveAsync(retrospectiveId, cancellationToken);
        if (retrospective is null)
        {
            return Result<RetrospectiveAccessContext>.Failure("Retrospective not found.", ResultError.NotFound);
        }

        Guid? participantId = null;
        var isParticipantAnonymous = false;
        if (caller.IsParticipantOf(retrospectiveId))
        {
            var participant = await db.Participants
                .AsNoTracking()
                .Where(p => p.Id == caller.ParticipantId && p.RetrospectiveId == retrospectiveId)
                .Select(p => new { p.Id, p.IsAnonymous })
                .SingleOrDefaultAsync(cancellationToken);
            if (participant is not null)
            {
                participantId = participant.Id;
                isParticipantAnonymous = participant.IsAnonymous;
            }
        }

        var isFacilitator = caller.UserId.HasValue && caller.UserId.Value == retrospective.CreatedByUserId;
        if (participantId is null)
        {
            if (!caller.UserId.HasValue ||
                !await IsWorkspaceMemberAsync(caller.UserId.Value, retrospective.WorkspaceId, cancellationToken))
            {
                return Result<RetrospectiveAccessContext>.Failure(
                    "You do not have access to this retrospective.",
                    ResultError.Forbidden);
            }

            if (!isFacilitator &&
                !await CanAccessTeamAsync(
                    caller.UserId.Value,
                    retrospective.WorkspaceId,
                    retrospective.TeamId,
                    cancellationToken))
            {
                return Result<RetrospectiveAccessContext>.Failure(
                    "You do not have access to this retrospective.",
                    ResultError.Forbidden);
            }
        }

        return Result<RetrospectiveAccessContext>.Success(
            CreateContext(retrospective, participantId, isParticipantAnonymous, isFacilitator));
    }

    public async Task<Result<RetrospectiveAccessContext>> GetSummaryAccessibleAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        var accessible = await GetAccessibleAsync(caller, retrospectiveId, cancellationToken);
        if (accessible.IsSuccess || !caller.UserId.HasValue)
        {
            return accessible;
        }

        var retrospective = await LoadRetrospectiveAsync(retrospectiveId, cancellationToken);
        if (retrospective is null)
        {
            return accessible;
        }

        if (!await IsWorkspaceMemberAsync(caller.UserId.Value, retrospective.WorkspaceId, cancellationToken) ||
            !await HasSharedSummaryAccessAsync(
                caller.UserId.Value,
                retrospectiveId,
                retrospective.Status,
                cancellationToken))
        {
            return accessible;
        }

        var isFacilitator = caller.UserId.Value == retrospective.CreatedByUserId;
        return Result<RetrospectiveAccessContext>.Success(
            CreateContext(retrospective, null, false, isFacilitator));
    }

    public async Task<Result<RetrospectiveAccessContext>> RequireParticipantAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        if (!caller.IsParticipantOf(retrospectiveId))
        {
            return Result<RetrospectiveAccessContext>.Failure(
                "A participant session is required for this action.",
                ResultError.Forbidden);
        }

        var retrospective = await LoadRetrospectiveAsync(retrospectiveId, cancellationToken);
        if (retrospective is null)
        {
            return Result<RetrospectiveAccessContext>.Failure("Retrospective not found.", ResultError.NotFound);
        }

        var participant = await db.Participants
            .AsNoTracking()
            .Where(p => p.Id == caller.ParticipantId && p.RetrospectiveId == retrospectiveId)
            .Select(p => new { p.Id, p.IsAnonymous, p.UserId })
            .SingleOrDefaultAsync(cancellationToken);
        if (participant is null)
        {
            return Result<RetrospectiveAccessContext>.Failure(
                "Participant session not found.",
                ResultError.Forbidden);
        }

        var isFacilitator = participant.UserId.HasValue && participant.UserId.Value == retrospective.CreatedByUserId;
        return Result<RetrospectiveAccessContext>.Success(
            CreateContext(retrospective, participant.Id, participant.IsAnonymous, isFacilitator));
    }

    public async Task<Result<RetrospectiveAccessContext>> RequireFacilitatorAsync(
        CallerContext caller,
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        var accessible = await GetAccessibleAsync(caller, retrospectiveId, cancellationToken);
        if (!accessible.IsSuccess)
        {
            return accessible;
        }

        if (!accessible.Data!.IsFacilitator)
        {
            return Result<RetrospectiveAccessContext>.Failure(
                "Only the facilitator can perform this action.",
                ResultError.Forbidden);
        }

        return accessible;
    }

    public Task<bool> IsWorkspaceMemberAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
        => db.WorkspaceMembers
            .AsNoTracking()
            .AnyAsync(m => m.WorkspaceId == workspaceId && m.UserId == userId, cancellationToken);

    public async Task<bool> CanAccessTeamAsync(
        Guid userId,
        Guid workspaceId,
        Guid teamId,
        CancellationToken cancellationToken = default)
    {
        var scope = await db.WorkspaceMembers
            .AsNoTracking()
            .Where(member => member.WorkspaceId == workspaceId && member.UserId == userId)
            .Select(member => (TeamAccessScope?)member.TeamAccessScope)
            .SingleOrDefaultAsync(cancellationToken);

        if (scope is null)
        {
            return false;
        }

        if (scope == TeamAccessScope.AllTeams)
        {
            return true;
        }

        return await db.TeamMembers
            .AsNoTracking()
            .AnyAsync(teamMember => teamMember.TeamId == teamId && teamMember.UserId == userId, cancellationToken);
    }

    private async Task<bool> HasSharedSummaryAccessAsync(
        Guid userId,
        Guid retrospectiveId,
        RetrospectiveStatus status,
        CancellationToken cancellationToken)
    {
        if (status != RetrospectiveStatus.Completed)
        {
            return false;
        }

        var assignedTeamIds = await db.TeamMembers
            .AsNoTracking()
            .Where(teamMember => teamMember.UserId == userId)
            .Select(teamMember => teamMember.TeamId)
            .ToListAsync(cancellationToken);
        if (assignedTeamIds.Count == 0)
        {
            return false;
        }

        return await db.SummaryShares
            .AsNoTracking()
            .AnyAsync(
                share => share.RetrospectiveId == retrospectiveId && assignedTeamIds.Contains(share.TeamId),
                cancellationToken);
    }

    private Task<RetrospectiveProjection?> LoadRetrospectiveAsync(
        Guid retrospectiveId,
        CancellationToken cancellationToken)
        => db.Retrospectives
            .AsNoTracking()
            .Where(r => r.Id == retrospectiveId)
            .Select(r => new RetrospectiveProjection(
                r.Id,
                r.TeamId,
                r.Team.WorkspaceId,
                r.CreatedByUserId,
                r.Status,
                r.IsFeedbackLocked,
                r.VotesPerParticipant))
            .SingleOrDefaultAsync(cancellationToken);

    private static RetrospectiveAccessContext CreateContext(
        RetrospectiveProjection retrospective,
        Guid? participantId,
        bool isParticipantAnonymous,
        bool isFacilitator)
        => new(
            retrospective.RetrospectiveId,
            retrospective.TeamId,
            retrospective.WorkspaceId,
            retrospective.CreatedByUserId,
            retrospective.Status,
            retrospective.IsFeedbackLocked,
            retrospective.VotesPerParticipant,
            participantId,
            isParticipantAnonymous,
            isFacilitator);

    private sealed record RetrospectiveProjection(
        Guid RetrospectiveId,
        Guid TeamId,
        Guid WorkspaceId,
        Guid CreatedByUserId,
        RetrospectiveStatus Status,
        bool IsFeedbackLocked,
        int VotesPerParticipant);
}
