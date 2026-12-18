using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Retro.Application.Notifications.Options;
using Retro.Application.Notifications.Services;
using Retro.Application.Outbox.Messages;
using Retro.Application.Outbox.Serialization;
using Retro.Application.Outbox.Services;
using Retro.Application.Workspaces.Services;
using Retro.Domain.Outbox.Enums;
using Retro.Domain.Teams.Entities;
using Retro.Domain.Workspaces.Entities;
using Retro.Domain.Workspaces.Enums;

namespace Retro.UnitTests.Notifications.Services;

[TestFixture]
public sealed class TeamNotificationServiceTests
{
    [Test]
    public async Task EnqueueSessionStarted_IsProOnly()
    {
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, plan: WorkspacePlan.Free);
        var service = CreateService(database);

        var queued = await service.EnqueueSessionStartedNotificationsAsync(seeded.Retrospective.Id);
        await database.Context.SaveChangesAsync();

        Assert.That(queued, Is.EqualTo(0));
        Assert.That(await database.Context.OutboxMessages.CountAsync(), Is.EqualTo(0));
    }

    [Test]
    public async Task EnqueueSessionStarted_QueuesOnlyUsersWithTeamAccessExcludingFacilitatorAndClosedAccounts()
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
        var service = CreateService(database);

        var queued = await service.EnqueueSessionStartedNotificationsAsync(seeded.Retrospective.Id);
        await database.Context.SaveChangesAsync();
        var messages = await database.Context.OutboxMessages.ToListAsync();
        var emails = messages
            .Select(message => JsonSerializer.Deserialize<SendEmailOutboxMessage>(message.Payload, OutboxJson.Options)!)
            .ToList();

        Assert.That(queued, Is.EqualTo(2));
        Assert.That(messages.All(message => message.MessageType == SendEmailOutboxMessage.MessageType), Is.True);
        Assert.That(messages.All(message => message.Status == OutboxStatus.Pending), Is.True);
        Assert.That(
            emails.Select(message => message.ToEmail),
            Is.EquivalentTo(new[] { allTeams.Email, selected.Email }));
        Assert.That(
            emails.All(message =>
                message.Subject.Contains(seeded.Retrospective.Title) &&
                message.TextBody.Contains($"https://retro.test/retrospectives/{seeded.Retrospective.Id}") &&
                message.FromAddress == "noreply@retro.test"),
            Is.True);
    }

    [Test]
    public async Task EnqueueSummaryShared_QueuesSelectedTeamMembersAndAllTeamsScope()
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
        var service = CreateService(database);

        var queued = await service.EnqueueSummarySharedNotificationsAsync(
            seeded.Retrospective.Id,
            [seeded.Team.Id],
            seeded.Facilitator.Id);
        await database.Context.SaveChangesAsync();
        var emails = (await database.Context.OutboxMessages.ToListAsync())
            .Select(message => JsonSerializer.Deserialize<SendEmailOutboxMessage>(message.Payload, OutboxJson.Options)!)
            .ToList();

        Assert.That(queued, Is.EqualTo(2));
        Assert.That(
            emails.Select(message => message.ToEmail),
            Is.EquivalentTo(new[] { allTeams.Email, selected.Email }));
        Assert.That(
            emails.All(message =>
                message.TextBody.Contains($"https://retro.test/retrospectives/{seeded.Retrospective.Id}/summary")),
            Is.True);
    }

    private static TeamNotificationService CreateService(TestDatabase database)
        => new(
            database.Context,
            new PlanService(database.Context),
            new Retro.Application.Outbox.Services.Outbox(database.Context),
            Options.Create(new EmailOptions
            {
                FromAddress = "noreply@retro.test",
                PublicBaseUrl = "https://retro.test"
            }));
}
