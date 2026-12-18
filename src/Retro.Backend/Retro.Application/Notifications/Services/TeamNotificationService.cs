using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Retro.Application.Common;
using Retro.Application.Notifications.Interfaces;
using Retro.Application.Notifications.Models;
using Retro.Application.Notifications.Options;
using Retro.Application.Workspaces.Interfaces;
using Retro.Domain.Workspaces.Enums;

namespace Retro.Application.Notifications.Services;

public sealed class TeamNotificationService(
    IRetroDbContext db,
    IPlanService planService,
    IEmailSender emailSender,
    IOptions<EmailOptions> emailOptions,
    ILogger<TeamNotificationService> logger) : ITeamNotificationService
{
    public async Task<int> NotifySessionStartedAsync(
        Guid retrospectiveId,
        CancellationToken cancellationToken = default)
    {
        var session = await LoadSessionAsync(retrospectiveId, cancellationToken);
        if (session is null)
        {
            return 0;
        }

        var planCheck = await planService.EnsureTeamNotificationsAllowedAsync(session.WorkspacePlan, cancellationToken);
        if (!planCheck.IsSuccess)
        {
            return 0;
        }

        var recipients = await db.WorkspaceMembers
            .AsNoTracking()
            .Where(member =>
                member.WorkspaceId == session.WorkspaceId &&
                member.UserId != session.FacilitatorUserId &&
                member.User.ClosedAt == null &&
                (member.TeamAccessScope == TeamAccessScope.AllTeams ||
                    db.TeamMembers.Any(teamMember =>
                        teamMember.TeamId == session.TeamId &&
                        teamMember.UserId == member.UserId)))
            .OrderBy(member => member.User.Email)
            .Select(member => new Recipient(member.User.Email, member.User.DisplayName))
            .ToListAsync(cancellationToken);

        var link = BuildLink($"retrospectives/{session.RetrospectiveId}");
        var subject = $"{session.TeamName}: {session.Title} is starting";
        var body =
            $"Hi {{0}},\n\n" +
            $"{session.FacilitatorName} started the retrospective \"{session.Title}\" for {session.TeamName} in {session.WorkspaceName}.\n\n" +
            $"Join here: {link}\n\n" +
            "You received this because you have access to this team in Retro.";

        return await SendAsync(recipients, subject, body, cancellationToken);
    }

    public async Task<int> NotifySummarySharedAsync(
        Guid retrospectiveId,
        IReadOnlyCollection<Guid> teamIds,
        Guid sharedByUserId,
        CancellationToken cancellationToken = default)
    {
        if (teamIds.Count == 0)
        {
            return 0;
        }

        var session = await LoadSessionAsync(retrospectiveId, cancellationToken);
        if (session is null)
        {
            return 0;
        }

        var targetTeamIds = teamIds.Distinct().ToList();
        var recipients = await db.WorkspaceMembers
            .AsNoTracking()
            .Where(member =>
                member.WorkspaceId == session.WorkspaceId &&
                member.UserId != sharedByUserId &&
                member.User.ClosedAt == null &&
                (member.TeamAccessScope == TeamAccessScope.AllTeams ||
                    db.TeamMembers.Any(teamMember =>
                        targetTeamIds.Contains(teamMember.TeamId) &&
                        teamMember.UserId == member.UserId)))
            .OrderBy(member => member.User.Email)
            .Select(member => new Recipient(member.User.Email, member.User.DisplayName))
            .ToListAsync(cancellationToken);

        var link = BuildLink($"retrospectives/{session.RetrospectiveId}/summary");
        var subject = $"{session.TeamName}: summary shared — {session.Title}";
        var body =
            $"Hi {{0}},\n\n" +
            $"The summary for \"{session.Title}\" ({session.TeamName}, {session.WorkspaceName}) has been shared with your team.\n\n" +
            $"View the summary: {link}\n\n" +
            "You received this because a summary was shared with a team you can access in Retro.";

        return await SendAsync(recipients, subject, body, cancellationToken);
    }

    private async Task<int> SendAsync(
        IReadOnlyCollection<Recipient> recipients,
        string subject,
        string bodyTemplate,
        CancellationToken cancellationToken)
    {
        var sent = 0;
        foreach (var recipient in recipients)
        {
            if (string.IsNullOrWhiteSpace(recipient.Email))
            {
                continue;
            }

            try
            {
                await emailSender.SendAsync(
                    new EmailMessage(
                        recipient.Email,
                        recipient.DisplayName,
                        emailOptions.Value.FromAddress,
                        subject,
                        string.Format(bodyTemplate, recipient.DisplayName)),
                    cancellationToken);
                sent++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(
                    ex,
                    "Failed to send team notification email to {Email}.",
                    recipient.Email);
            }
        }

        return sent;
    }

    private async Task<SessionNotificationContext?> LoadSessionAsync(
        Guid retrospectiveId,
        CancellationToken cancellationToken)
        => await db.Retrospectives
            .AsNoTracking()
            .Where(retrospective => retrospective.Id == retrospectiveId)
            .Select(retrospective => new SessionNotificationContext(
                retrospective.Id,
                retrospective.Title,
                retrospective.TeamId,
                retrospective.Team.Name,
                retrospective.Team.WorkspaceId,
                retrospective.Team.Workspace.Name,
                retrospective.Team.Workspace.Plan,
                retrospective.CreatedByUserId,
                retrospective.CreatedBy.DisplayName))
            .SingleOrDefaultAsync(cancellationToken);

    private string BuildLink(string relativePath)
        => $"{emailOptions.Value.PublicBaseUrl.TrimEnd('/')}/{relativePath.TrimStart('/')}";

    private sealed record Recipient(string Email, string DisplayName);

    private sealed record SessionNotificationContext(
        Guid RetrospectiveId,
        string Title,
        Guid TeamId,
        string TeamName,
        Guid WorkspaceId,
        string WorkspaceName,
        WorkspacePlan WorkspacePlan,
        Guid FacilitatorUserId,
        string FacilitatorName);
}
