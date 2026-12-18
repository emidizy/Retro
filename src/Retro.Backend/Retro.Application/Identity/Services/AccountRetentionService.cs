using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Retro.Application.Common;
using Retro.Application.Identity.Interfaces;
using Retro.Application.Identity.Options;

namespace Retro.Application.Identity.Services;

public sealed class AccountRetentionService : IAccountRetentionService
{
    private readonly IRetroDbContext _db;
    private readonly ILogger<AccountRetentionService> _logger;
    private readonly int _retentionDays;

    public AccountRetentionService(
        IRetroDbContext db,
        IOptions<AccountRetentionOptions> options,
        ILogger<AccountRetentionService> logger)
    {
        _db = db;
        _logger = logger;
        var retentionDays = options.Value.ClosedAccountRetentionDays;
        if (retentionDays < 1)
        {
            throw new InvalidOperationException(
                $"{AccountRetentionOptions.SectionName}:{nameof(AccountRetentionOptions.ClosedAccountRetentionDays)} must be at least 1.");
        }

        _retentionDays = retentionDays;
    }

    public async Task<Result<int>> PurgeExpiredAccountsAsync(CancellationToken cancellationToken = default)
    {
        var cutoff = DateTime.UtcNow.AddDays(-_retentionDays);
        var expiredUsers = await _db.Users
            .Where(user => user.ClosedAt != null && user.ClosedAt <= cutoff)
            .ToListAsync(cancellationToken);

        if (expiredUsers.Count == 0)
        {
            return Result<int>.Success(0);
        }

        foreach (var user in expiredUsers)
        {
            var ownedWorkspaces = await _db.Workspaces
                .Where(workspace => workspace.OwnerUserId == user.Id)
                .ToListAsync(cancellationToken);
            var ownedWorkspaceIds = ownedWorkspaces.Select(workspace => workspace.Id).ToHashSet();

            var memberships = await _db.WorkspaceMembers
                .Where(member => member.UserId == user.Id)
                .ToListAsync(cancellationToken);
            if (memberships.Count > 0)
            {
                _db.WorkspaceMembers.RemoveRange(memberships);
            }

            var teamMemberships = await _db.TeamMembers
                .Where(teamMember => teamMember.UserId == user.Id)
                .ToListAsync(cancellationToken);
            if (teamMemberships.Count > 0)
            {
                _db.TeamMembers.RemoveRange(teamMemberships);
            }

            var workspaceInvitations = await _db.WorkspaceInvitations
                .Where(invitation => invitation.InvitedByUserId == user.Id)
                .ToListAsync(cancellationToken);
            if (workspaceInvitations.Count > 0)
            {
                _db.WorkspaceInvitations.RemoveRange(workspaceInvitations);
            }

            var summaryShares = await _db.SummaryShares
                .Where(share => share.SharedByUserId == user.Id)
                .Select(share => new
                {
                    Share = share,
                    WorkspaceId = share.Retrospective.Team.WorkspaceId,
                    WorkspaceOwnerId = share.Retrospective.Team.Workspace.OwnerUserId
                })
                .ToListAsync(cancellationToken);
            foreach (var item in summaryShares)
            {
                if (ownedWorkspaceIds.Contains(item.WorkspaceId))
                {
                    _db.SummaryShares.Remove(item.Share);
                }
                else
                {
                    item.Share.ReassignSharer(item.WorkspaceOwnerId);
                }
            }

            var createdForOtherWorkspaces = ownedWorkspaceIds.Count == 0
                ? await _db.Retrospectives
                    .Where(retrospective => retrospective.CreatedByUserId == user.Id)
                    .Select(retrospective => new { Retrospective = retrospective, WorkspaceOwnerId = retrospective.Team.Workspace.OwnerUserId })
                    .ToListAsync(cancellationToken)
                : await _db.Retrospectives
                    .Where(retrospective => retrospective.CreatedByUserId == user.Id &&
                        !ownedWorkspaceIds.Contains(retrospective.Team.WorkspaceId))
                    .Select(retrospective => new { Retrospective = retrospective, WorkspaceOwnerId = retrospective.Team.Workspace.OwnerUserId })
                    .ToListAsync(cancellationToken);

            foreach (var item in createdForOtherWorkspaces)
            {
                item.Retrospective.ReassignCreator(item.WorkspaceOwnerId);
            }

            var participants = ownedWorkspaceIds.Count == 0
                ? await _db.Participants
                    .Where(participant => participant.UserId == user.Id)
                    .ToListAsync(cancellationToken)
                : await _db.Participants
                    .Where(participant => participant.UserId == user.Id &&
                        !ownedWorkspaceIds.Contains(participant.Retrospective.Team.WorkspaceId))
                    .ToListAsync(cancellationToken);

            foreach (var participant in participants)
            {
                participant.AnonymizeForClosedAccount();
            }

            if (ownedWorkspaces.Count > 0)
            {
                _db.Workspaces.RemoveRange(ownedWorkspaces);
            }

            await _db.SaveChangesAsync(cancellationToken);
            _db.Users.Remove(user);
            await _db.SaveChangesAsync(cancellationToken);
        }

        _logger.LogInformation(
            "Purged {Count} closed account(s) past the {Days}-day retention window.",
            expiredUsers.Count,
            _retentionDays);
        return Result<int>.Success(expiredUsers.Count);
    }
}
