using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using Retro.Application.Common;
using Retro.Application.Notifications.Interfaces;
using Retro.Application.Retrospectives.Services;
using Retro.Application.Summaries.Dtos;
using Retro.Application.Summaries.Services;
using Retro.Application.Workspaces.Services;
using Retro.Domain.Retrospectives.Enums;
using Retro.Domain.Teams.Entities;
using Retro.Domain.Workspaces.Entities;
using Retro.Domain.Workspaces.Enums;

namespace Retro.UnitTests.Summaries.Services;

[TestFixture]
public sealed class SummaryShareServiceTests
{
    [Test]
    public async Task Share_IsProOnly()
    {
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(
            database,
            status: RetrospectiveStatus.Completed,
            plan: WorkspacePlan.Free);
        var notifications = new RecordingTeamNotificationService();
        var service = CreateService(database, notifications);
        var caller = new CallerContext(seeded.Facilitator.Id, null, null);

        var result = await service.ShareAsync(
            caller,
            seeded.Retrospective.Id,
            new ShareSummaryRequest { AllTeams = true });

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(await database.Context.SummaryShares.CountAsync(), Is.EqualTo(0));
        Assert.That(notifications.SharedCalls, Is.Empty);
    }

    [Test]
    public async Task Share_ByFacilitator_CreatesSharesNotifiesOnlyNewTeamsAndAllowsTeamAccess()
    {
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(
            database,
            status: RetrospectiveStatus.Completed,
            plan: WorkspacePlan.Pro);
        var secondTeam = new Team(seeded.Workspace.Id, "Second Team");
        await database.Context.Teams.AddAsync(secondTeam);
        var member = await TestData.AddUserAsync(database, "member@test.local", "Member");
        await database.Context.WorkspaceMembers.AddAsync(
            new WorkspaceMember(seeded.Workspace.Id, member.Id, WorkspaceRole.Member, TeamAccessScope.SelectedTeams));
        await database.Context.TeamMembers.AddAsync(new TeamMember(secondTeam.Id, member.Id));
        await database.Context.SaveChangesAsync();
        var notifications = new RecordingTeamNotificationService();
        var service = CreateService(database, notifications);
        var caller = new CallerContext(seeded.Facilitator.Id, null, null);

        var result = await service.ShareAsync(
            caller,
            seeded.Retrospective.Id,
            new ShareSummaryRequest { TeamIds = [secondTeam.Id] });

        Assert.That(result.IsSuccess, Is.True, result.Message);
        Assert.That(result.Data!.CanManageShares, Is.True);
        Assert.That(result.Data!.AllowsSummarySharing, Is.True);
        var sharedTeam = result.Data!.Teams.Single(team => team.Id == secondTeam.Id);
        Assert.That(sharedTeam.IsShared, Is.True);
        Assert.That(await database.Context.SummaryShares.CountAsync(share =>
            share.RetrospectiveId == seeded.Retrospective.Id && share.TeamId == secondTeam.Id), Is.EqualTo(1));
        Assert.That(notifications.SharedCalls, Has.Count.EqualTo(1));
        Assert.That(notifications.SharedCalls[0].TeamIds, Is.EquivalentTo(new[] { secondTeam.Id }));

        var policy = new RetrospectiveAccessPolicy(database.Context);
        var summaryAccessible = await policy.GetSummaryAccessibleAsync(
            new CallerContext(member.Id, null, null),
            seeded.Retrospective.Id);
        Assert.That(summaryAccessible.IsSuccess, Is.True, summaryAccessible.Message);

        var reshare = await service.ShareAsync(
            caller,
            seeded.Retrospective.Id,
            new ShareSummaryRequest { TeamIds = [secondTeam.Id] });
        Assert.That(reshare.IsSuccess, Is.True);
        Assert.That(notifications.SharedCalls, Has.Count.EqualTo(1));

        var unshareAll = await service.ShareAsync(
            caller,
            seeded.Retrospective.Id,
            new ShareSummaryRequest { TeamIds = [] });
        Assert.That(unshareAll.IsSuccess, Is.True, unshareAll.Message);
        Assert.That(unshareAll.Data!.Teams.All(team => !team.IsShared), Is.True);
        Assert.That(await database.Context.SummaryShares.CountAsync(), Is.EqualTo(0));
    }

    [Test]
    public async Task Share_RequiresFacilitatorOrWorkspaceAdmin()
    {
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(
            database,
            status: RetrospectiveStatus.Completed,
            plan: WorkspacePlan.Pro);
        var member = await TestData.AddUserAsync(database, "member@test.local", "Member");
        await database.Context.WorkspaceMembers.AddAsync(
            new WorkspaceMember(seeded.Workspace.Id, member.Id, WorkspaceRole.Member, TeamAccessScope.AllTeams));
        await database.Context.SaveChangesAsync();
        var notifications = new RecordingTeamNotificationService();
        var service = CreateService(database, notifications);

        var result = await service.ShareAsync(
            new CallerContext(member.Id, null, null),
            seeded.Retrospective.Id,
            new ShareSummaryRequest { AllTeams = true });

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(notifications.SharedCalls, Is.Empty);
    }

    [Test]
    public async Task GetOptions_ReturnsNonManagerSummaryOnlyOptions()
    {
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(
            database,
            status: RetrospectiveStatus.Completed,
            plan: WorkspacePlan.Pro);
        var member = await TestData.AddUserAsync(database, "member@test.local", "Member");
        await database.Context.WorkspaceMembers.AddAsync(
            new WorkspaceMember(seeded.Workspace.Id, member.Id, WorkspaceRole.Member, TeamAccessScope.AllTeams));
        await database.Context.SaveChangesAsync();
        var service = CreateService(database, new RecordingTeamNotificationService());

        var result = await service.GetOptionsAsync(
            new CallerContext(member.Id, null, null),
            seeded.Retrospective.Id);

        Assert.That(result.IsSuccess, Is.True, result.Message);
        Assert.That(result.Data!.CanManageShares, Is.False);
        Assert.That(result.Data!.AllowsSummarySharing, Is.True);
        Assert.That(result.Data!.Teams, Is.Empty);
    }

    private static SummaryShareService CreateService(
        TestDatabase database,
        ITeamNotificationService notifications)
        => new(
            database.Context,
            new RetrospectiveAccessPolicy(database.Context),
            new PlanService(database.Context),
            notifications);

    private sealed class RecordingTeamNotificationService : ITeamNotificationService
    {
        public List<(Guid RetrospectiveId, Guid[] TeamIds, Guid SharedByUserId)> SharedCalls { get; } = [];

        public Task<int> EnqueueSessionStartedNotificationsAsync(Guid retrospectiveId, CancellationToken cancellationToken = default)
            => Task.FromResult(0);

        public Task<int> EnqueueSummarySharedNotificationsAsync(
            Guid retrospectiveId,
            IReadOnlyCollection<Guid> teamIds,
            Guid sharedByUserId,
            CancellationToken cancellationToken = default)
        {
            SharedCalls.Add((retrospectiveId, teamIds.ToArray(), sharedByUserId));
            return Task.FromResult(teamIds.Count);
        }
    }
}
