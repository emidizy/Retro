using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Retro.Application.Notifications.Interfaces;
using Retro.Application.Notifications.Models;
using Retro.Application.Notifications.Options;
using Retro.Application.Notifications.Services;
using Retro.Application.Workspaces.Services;
using Retro.Domain.Teams.Entities;
using Retro.Domain.Workspaces.Entities;
using Retro.Domain.Workspaces.Enums;

namespace Retro.UnitTests.Notifications.Services;

[TestFixture]
public sealed class TeamNotificationServiceTests
{
    [Test]
    public async Task NotifySessionStarted_IsProOnly()
    {
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, plan: WorkspacePlan.Free);
        var sender = new RecordingEmailSender();
        var service = CreateService(database, sender);

        var sent = await service.NotifySessionStartedAsync(seeded.Retrospective.Id);

        Assert.That(sent, Is.EqualTo(0));
        Assert.That(sender.Messages, Is.Empty);
    }

    [Test]
    public async Task NotifySessionStarted_SendsOnlyToUsersWithTeamAccessExcludingFacilitatorAndClosedAccounts()
    {
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, plan: WorkspacePlan.Pro);
        var secondTeam = new Team(seeded.Workspace.Id, "Second Team");
        await database.Context.Teams.AddAsync(secondTeam);
        var allTeams = await TestData.AddUserAsync(database, "all@test.local", "All Teams");
        var selected = await TestData.AddUserAsync(database, "selected@test.local", "Selected");
        var other = await TestData.AddUserAsync(database, "other@test.local", "Other");
        var closed = await TestData.AddUserAsync(database, "closed@test.local", "Closed");
        closed.CloseAccount();
        await database.Context.WorkspaceMembers.AddRangeAsync(
            new WorkspaceMember(seeded.Workspace.Id, allTeams.Id, WorkspaceRole.Member, TeamAccessScope.AllTeams),
            new WorkspaceMember(seeded.Workspace.Id, selected.Id, WorkspaceRole.Member, TeamAccessScope.SelectedTeams),
            new WorkspaceMember(seeded.Workspace.Id, other.Id, WorkspaceRole.Member, TeamAccessScope.SelectedTeams),
            new WorkspaceMember(seeded.Workspace.Id, closed.Id, WorkspaceRole.Member, TeamAccessScope.SelectedTeams));
        await database.Context.TeamMembers.AddRangeAsync(
            new TeamMember(seeded.Team.Id, selected.Id),
            new TeamMember(secondTeam.Id, other.Id),
            new TeamMember(seeded.Team.Id, closed.Id));
        await database.Context.SaveChangesAsync();
        var sender = new RecordingEmailSender();
        var service = CreateService(database, sender);

        var sent = await service.NotifySessionStartedAsync(seeded.Retrospective.Id);

        Assert.That(sent, Is.EqualTo(2));
        Assert.That(
            sender.Messages.Select(message => message.ToEmail),
            Is.EquivalentTo(new[] { allTeams.Email, selected.Email }));
        Assert.That(
            sender.Messages.All(message =>
                message.Subject.Contains(seeded.Retrospective.Title) &&
                message.TextBody.Contains($"https://retro.test/retrospectives/{seeded.Retrospective.Id}") &&
                message.FromAddress == "noreply@retro.test"),
            Is.True);
    }

    [Test]
    public async Task NotifySummaryShared_SendsToSelectedTeamMembersAndAllTeamsScope()
    {
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, plan: WorkspacePlan.Pro);
        var secondTeam = new Team(seeded.Workspace.Id, "Second Team");
        await database.Context.Teams.AddAsync(secondTeam);
        var allTeams = await TestData.AddUserAsync(database, "all@test.local", "All Teams");
        var selected = await TestData.AddUserAsync(database, "selected@test.local", "Selected");
        var other = await TestData.AddUserAsync(database, "other@test.local", "Other");
        await database.Context.WorkspaceMembers.AddRangeAsync(
            new WorkspaceMember(seeded.Workspace.Id, allTeams.Id, WorkspaceRole.Member, TeamAccessScope.AllTeams),
            new WorkspaceMember(seeded.Workspace.Id, selected.Id, WorkspaceRole.Member, TeamAccessScope.SelectedTeams),
            new WorkspaceMember(seeded.Workspace.Id, other.Id, WorkspaceRole.Member, TeamAccessScope.SelectedTeams));
        await database.Context.TeamMembers.AddRangeAsync(
            new TeamMember(seeded.Team.Id, selected.Id),
            new TeamMember(secondTeam.Id, other.Id));
        await database.Context.SaveChangesAsync();
        var sender = new RecordingEmailSender();
        var service = CreateService(database, sender);

        var sent = await service.NotifySummarySharedAsync(
            seeded.Retrospective.Id,
            [seeded.Team.Id],
            seeded.Facilitator.Id);

        Assert.That(sent, Is.EqualTo(2));
        Assert.That(
            sender.Messages.Select(message => message.ToEmail),
            Is.EquivalentTo(new[] { allTeams.Email, selected.Email }));
        Assert.That(
            sender.Messages.All(message =>
                message.TextBody.Contains($"https://retro.test/retrospectives/{seeded.Retrospective.Id}/summary")),
            Is.True);
    }

    private static TeamNotificationService CreateService(TestDatabase database, IEmailSender sender)
        => new(
            database.Context,
            new PlanService(database.Context),
            sender,
            Options.Create(new EmailOptions
            {
                FromAddress = "noreply@retro.test",
                PublicBaseUrl = "https://retro.test"
            }),
            NullLogger<TeamNotificationService>.Instance);

    private sealed class RecordingEmailSender : IEmailSender
    {
        public List<EmailMessage> Messages { get; } = [];

        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            Messages.Add(message);
            return Task.CompletedTask;
        }
    }
}
