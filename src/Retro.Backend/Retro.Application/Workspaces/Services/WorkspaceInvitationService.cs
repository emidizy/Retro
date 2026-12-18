using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Retro.Application.Common;
using Retro.Application.Notifications.Options;
using Retro.Application.Observability.Interfaces;
using Retro.Application.Outbox.Interfaces;
using Retro.Application.Outbox.Messages;
using Retro.Application.Workspaces.Dtos;
using Retro.Application.Workspaces.Interfaces;
using Retro.Domain.Teams.Entities;
using Retro.Domain.Workspaces.Entities;
using Retro.Domain.Workspaces.Enums;

namespace Retro.Application.Workspaces.Services;

public sealed class WorkspaceInvitationService(
    IRetroDbContext db,
    IWorkspaceService workspaceService,
    IPlanService planService,
    IOutbox outbox,
    IOptions<EmailOptions> emailOptions,
    IRetroMetrics metrics,
    ILogger<WorkspaceInvitationService> logger) : IWorkspaceInvitationService
{
    private const int InvitationLifetimeDays = 7;

    public async Task<Result<WorkspaceInvitationDto>> CreateAsync(
        Guid userId,
        Guid workspaceId,
        CreateWorkspaceInvitationRequest request,
        CancellationToken cancellationToken = default)
    {
        var adminCheck = await workspaceService.EnsureAdminAsync(userId, workspaceId, cancellationToken);
        if (!adminCheck.IsSuccess)
        {
            return Result<WorkspaceInvitationDto>.Failure(adminCheck.Message, adminCheck.Error);
        }

        if (!Enum.IsDefined(request.Role))
        {
            return Result<WorkspaceInvitationDto>.Failure("A valid role is required.");
        }

        if (request.Role == WorkspaceRole.Owner)
        {
            return Result<WorkspaceInvitationDto>.Failure("The owner role cannot be assigned.");
        }

        if (!Enum.IsDefined(request.TeamAccessScope))
        {
            return Result<WorkspaceInvitationDto>.Failure("A valid team access option is required.");
        }

        var rawEmail = request.Email?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(rawEmail) || !MailAddress.TryCreate(rawEmail, out _))
        {
            return Result<WorkspaceInvitationDto>.Failure("A valid email address is required.");
        }

        var email = rawEmail.ToLowerInvariant();
        var workspace = await db.Workspaces
            .AsNoTracking()
            .SingleOrDefaultAsync(w => w.Id == workspaceId, cancellationToken);
        if (workspace is null)
        {
            return Result<WorkspaceInvitationDto>.Failure("Workspace not found.", ResultError.NotFound);
        }

        var existingMember = await db.WorkspaceMembers
            .AsNoTracking()
            .AnyAsync(
                m => m.WorkspaceId == workspaceId && m.User.Email.ToLower() == email,
                cancellationToken);
        if (existingMember)
        {
            return Result<WorkspaceInvitationDto>.Failure(
                "This person is already a member of the workspace.",
                ResultError.Conflict);
        }

        var seatCheck = await planService.EnsureCanAddMemberAsync(workspaceId, cancellationToken);
        if (!seatCheck.IsSuccess)
        {
            return Result<WorkspaceInvitationDto>.Failure(seatCheck.Message, seatCheck.Error);
        }

        var teamAccessScope = request.Role == WorkspaceRole.Admin
            ? TeamAccessScope.AllTeams
            : request.TeamAccessScope;
        var selectedTeamIds = new List<Guid>();
        if (teamAccessScope == TeamAccessScope.SelectedTeams)
        {
            selectedTeamIds = (request.TeamIds ?? []).Distinct().ToList();
            if (selectedTeamIds.Count == 0)
            {
                return Result<WorkspaceInvitationDto>.Failure("Select at least one team or all teams.");
            }

            var validTeamIds = await db.Teams
                .AsNoTracking()
                .Where(team => team.WorkspaceId == workspaceId && selectedTeamIds.Contains(team.Id))
                .Select(team => team.Id)
                .ToListAsync(cancellationToken);
            if (validTeamIds.Count != selectedTeamIds.Count)
            {
                return Result<WorkspaceInvitationDto>.Failure(
                    "One or more selected teams do not belong to this workspace.",
                    ResultError.Invalid);
            }

            selectedTeamIds = validTeamIds;
        }

        var pendingExisting = await db.WorkspaceInvitations
            .Where(invitation =>
                invitation.WorkspaceId == workspaceId &&
                invitation.Email == email &&
                invitation.AcceptedAt == null &&
                invitation.RevokedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var pending in pendingExisting)
        {
            pending.Revoke();
        }

        var token = GenerateToken();
        var expiresAt = DateTime.UtcNow.AddDays(InvitationLifetimeDays);
        var emailSent = workspace.Plan == WorkspacePlan.Pro;
        var invitation = new WorkspaceInvitation(
            workspaceId,
            email,
            request.Role,
            teamAccessScope,
            selectedTeamIds,
            userId,
            HashToken(token),
            expiresAt,
            emailSent);
        await db.WorkspaceInvitations.AddAsync(invitation, cancellationToken);

        var link = BuildLink($"invite/{token}");
        if (emailSent)
        {
            var inviterName = await db.Users
                .AsNoTracking()
                .Where(user => user.Id == userId)
                .Select(user => user.DisplayName)
                .SingleOrDefaultAsync(cancellationToken) ?? "A workspace admin";
            var subject = $"You're invited to join {workspace.Name} on Retro";
            var body =
                $"Hi,\n\n" +
                $"{inviterName} invited you to join the workspace \"{workspace.Name}\" on Retro.\n\n" +
                $"Accept the invitation: {link}\n\n" +
                "This invitation expires in 7 days. If you weren't expecting it, you can ignore this email.";
            outbox.Enqueue(new SendEmailOutboxMessage(email, email, subject, body));
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation(
            "Workspace invitation {InvitationId} created for workspace {WorkspaceId} (email sent: {EmailSent})",
            invitation.Id,
            workspaceId,
            emailSent);

        return Result<WorkspaceInvitationDto>.Success(Map(invitation, link));
    }

    public async Task<Result<List<WorkspaceInvitationDto>>> ListPendingAsync(
        Guid userId,
        Guid workspaceId,
        CancellationToken cancellationToken = default)
    {
        var adminCheck = await workspaceService.EnsureAdminAsync(userId, workspaceId, cancellationToken);
        if (!adminCheck.IsSuccess)
        {
            return Result<List<WorkspaceInvitationDto>>.Failure(adminCheck.Message, adminCheck.Error);
        }

        var now = DateTime.UtcNow;
        var invitations = await db.WorkspaceInvitations
            .AsNoTracking()
            .Where(invitation =>
                invitation.WorkspaceId == workspaceId &&
                invitation.AcceptedAt == null &&
                invitation.RevokedAt == null &&
                invitation.ExpiresAt > now)
            .OrderByDescending(invitation => invitation.CreatedAt)
            .ToListAsync(cancellationToken);

        return Result<List<WorkspaceInvitationDto>>.Success(
            invitations.Select(invitation => Map(invitation, null)).ToList());
    }

    public async Task<Result<bool>> RevokeAsync(
        Guid userId,
        Guid workspaceId,
        Guid invitationId,
        CancellationToken cancellationToken = default)
    {
        var adminCheck = await workspaceService.EnsureAdminAsync(userId, workspaceId, cancellationToken);
        if (!adminCheck.IsSuccess)
        {
            return Result<bool>.Failure(adminCheck.Message, adminCheck.Error);
        }

        var invitation = await db.WorkspaceInvitations
            .SingleOrDefaultAsync(
                item => item.Id == invitationId && item.WorkspaceId == workspaceId,
                cancellationToken);
        if (invitation is null)
        {
            return Result<bool>.Failure("Invitation not found.", ResultError.NotFound);
        }

        if (invitation.AcceptedAt is not null)
        {
            return Result<bool>.Failure("Accepted invitations cannot be revoked.", ResultError.Conflict);
        }

        if (invitation.RevokedAt is null)
        {
            invitation.Revoke();
            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Workspace invitation {InvitationId} revoked", invitationId);
        }

        return Result<bool>.Success(true);
    }

    public async Task<Result<WorkspaceInvitationPreviewDto>> GetPreviewAsync(
        Guid userId,
        string token,
        CancellationToken cancellationToken = default)
    {
        var invitation = await FindActiveAsync(token, cancellationToken);
        if (invitation is null)
        {
            return Result<WorkspaceInvitationPreviewDto>.Failure(
                "This invitation is invalid or has expired.",
                ResultError.NotFound);
        }

        var user = await db.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null || user.IsClosed)
        {
            return Result<WorkspaceInvitationPreviewDto>.Failure(
                "Authentication required.",
                ResultError.Unauthorized);
        }

        var emailMatches = string.Equals(user.Email, invitation.Email, StringComparison.OrdinalIgnoreCase);
        return Result<WorkspaceInvitationPreviewDto>.Success(new WorkspaceInvitationPreviewDto
        {
            WorkspaceName = invitation.Workspace.Name,
            Email = emailMatches ? invitation.Email : null,
            Role = invitation.Role,
            ExpiresAt = invitation.ExpiresAt,
            EmailMatches = emailMatches
        });
    }

    public async Task<Result<AcceptWorkspaceInvitationResponse>> AcceptAsync(
        Guid userId,
        string token,
        CancellationToken cancellationToken = default)
    {
        var invitation = await FindActiveAsync(token, cancellationToken);
        if (invitation is null)
        {
            return Result<AcceptWorkspaceInvitationResponse>.Failure(
                "This invitation is invalid or has expired.",
                ResultError.NotFound);
        }

        var user = await db.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null || user.IsClosed)
        {
            return Result<AcceptWorkspaceInvitationResponse>.Failure(
                "Authentication required.",
                ResultError.Unauthorized);
        }

        if (!string.Equals(user.Email, invitation.Email, StringComparison.OrdinalIgnoreCase))
        {
            return Result<AcceptWorkspaceInvitationResponse>.Failure(
                "This invitation was sent to a different email address. Contact the person who sent the invite, or sign out and sign in with the invited email address.",
                ResultError.Forbidden);
        }

        var existingMember = await db.WorkspaceMembers
            .AsNoTracking()
            .AnyAsync(
                member => member.WorkspaceId == invitation.WorkspaceId && member.UserId == userId,
                cancellationToken);
        if (existingMember)
        {
            return Result<AcceptWorkspaceInvitationResponse>.Failure(
                "You are already a member of this workspace.",
                ResultError.Conflict);
        }

        var seatCheck = await planService.EnsureCanAddMemberAsync(invitation.WorkspaceId, cancellationToken);
        if (!seatCheck.IsSuccess)
        {
            return Result<AcceptWorkspaceInvitationResponse>.Failure(seatCheck.Message, seatCheck.Error);
        }

        var teamAccessScope = invitation.Role is WorkspaceRole.Owner or WorkspaceRole.Admin
            ? TeamAccessScope.AllTeams
            : invitation.TeamAccessScope;
        var selectedTeamIds = new List<Guid>();
        if (teamAccessScope == TeamAccessScope.SelectedTeams)
        {
            var invitedTeamIds = invitation.GetTeamIds();
            selectedTeamIds = invitedTeamIds.Count == 0
                ? []
                : await db.Teams
                    .AsNoTracking()
                    .Where(team =>
                        team.WorkspaceId == invitation.WorkspaceId &&
                        invitedTeamIds.Contains(team.Id))
                    .Select(team => team.Id)
                    .ToListAsync(cancellationToken);
            if (selectedTeamIds.Count == 0)
            {
                return Result<AcceptWorkspaceInvitationResponse>.Failure(
                    "The teams assigned to this invitation are no longer available.",
                    ResultError.Invalid);
            }
        }

        var member = new WorkspaceMember(invitation.WorkspaceId, userId, invitation.Role, teamAccessScope);
        await db.WorkspaceMembers.AddAsync(member, cancellationToken);
        foreach (var teamId in selectedTeamIds)
        {
            await db.TeamMembers.AddAsync(new TeamMember(teamId, userId), cancellationToken);
        }

        invitation.MarkAccepted();
        await db.SaveChangesAsync(cancellationToken);
        metrics.WorkspaceMemberAdded();
        logger.LogInformation(
            "Workspace invitation {InvitationId} accepted by user {UserReference}",
            invitation.Id,
            user.Reference);

        return Result<AcceptWorkspaceInvitationResponse>.Success(new AcceptWorkspaceInvitationResponse
        {
            WorkspaceId = invitation.WorkspaceId,
            WorkspaceName = invitation.Workspace.Name
        });
    }

    private async Task<WorkspaceInvitation?> FindActiveAsync(string token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var hash = HashToken(token);
        var now = DateTime.UtcNow;
        return await db.WorkspaceInvitations
            .Include(invitation => invitation.Workspace)
            .SingleOrDefaultAsync(
                invitation =>
                    invitation.TokenHash == hash &&
                    invitation.AcceptedAt == null &&
                    invitation.RevokedAt == null &&
                    invitation.ExpiresAt > now,
                cancellationToken);
    }

    private static WorkspaceInvitationDto Map(WorkspaceInvitation invitation, string? inviteLink) => new()
    {
        Id = invitation.Id,
        Email = invitation.Email,
        Role = invitation.Role,
        TeamAccessScope = invitation.TeamAccessScope,
        TeamIds = invitation.GetTeamIds(),
        CreatedAt = invitation.CreatedAt,
        ExpiresAt = invitation.ExpiresAt,
        EmailSent = invitation.EmailSent,
        InviteLink = inviteLink
    };

    private string BuildLink(string relativePath)
        => $"{emailOptions.Value.PublicBaseUrl.TrimEnd('/')}/{relativePath.TrimStart('/')}";

    private static string GenerateToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }

    private static string HashToken(string token)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
}
