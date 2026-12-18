using NUnit.Framework;
using Retro.Application.Common;
using Retro.Application.Summaries.Dtos;
using Retro.Application.Workspaces.Services;
using Retro.Domain.Identity.Entities;
using Retro.Domain.Retrospectives.Enums;
using Retro.Domain.Workspaces.Entities;
using Retro.Domain.Workspaces.Enums;

namespace Retro.UnitTests.Workspaces.Services;

public class PlanServiceTests
{
    [Test]
    public async Task GetPlanLimits_ReturnsConfiguredFreeAndProLimits()
    {
        // Arrange
        using var database = new TestDatabase();
        var service = new PlanService(database.Context);

        // Act
        var result = await service.GetPlanLimitsAsync();

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data, Has.Count.EqualTo(2));

        var free = result.Data!.Single(plan => plan.Plan == WorkspacePlan.Free);
        Assert.That(free.MaxWorkspaces, Is.EqualTo(1));
        Assert.That(free.MaxTeamsPerWorkspace, Is.EqualTo(1));
        Assert.That(free.MaxMembersPerWorkspace, Is.EqualTo(8));
        Assert.That(free.MaxParticipantsPerRetrospective, Is.EqualTo(8));
        Assert.That(free.HistoryDays, Is.EqualTo(30));
        Assert.That(free.AllowsNonClassicTemplates, Is.False);
        Assert.That(free.AllowsCustomColumns, Is.False);
        Assert.That(free.AllowsCsvExport, Is.False);
        Assert.That(free.AllowsTeamNotifications, Is.False);
        Assert.That(free.AllowsSummarySharing, Is.False);

        var pro = result.Data!.Single(plan => plan.Plan == WorkspacePlan.Pro);
        Assert.That(pro.MaxWorkspaces, Is.Null);
        Assert.That(pro.MaxTeamsPerWorkspace, Is.Null);
        Assert.That(pro.MaxMembersPerWorkspace, Is.Null);
        Assert.That(pro.MaxParticipantsPerRetrospective, Is.Null);
        Assert.That(pro.HistoryDays, Is.Null);
        Assert.That(pro.AllowsNonClassicTemplates, Is.True);
        Assert.That(pro.AllowsCustomColumns, Is.True);
        Assert.That(pro.AllowsCsvExport, Is.True);
        Assert.That(pro.AllowsTeamNotifications, Is.True);
        Assert.That(pro.AllowsSummarySharing, Is.True);
    }

    [Test]
    public async Task TeamNotificationsAndSummarySharing_AreProFeatures()
    {
        using var database = new TestDatabase();
        var service = new PlanService(database.Context);

        var notificationsFree = await service.EnsureTeamNotificationsAllowedAsync(WorkspacePlan.Free);
        var sharingFree = await service.EnsureSummarySharingAllowedAsync(WorkspacePlan.Free);
        var notificationsPro = await service.EnsureTeamNotificationsAllowedAsync(WorkspacePlan.Pro);
        var sharingPro = await service.EnsureSummarySharingAllowedAsync(WorkspacePlan.Pro);

        Assert.That(notificationsFree.IsSuccess, Is.False);
        Assert.That(notificationsFree.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(sharingFree.IsSuccess, Is.False);
        Assert.That(sharingFree.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(notificationsPro.IsSuccess, Is.True);
        Assert.That(sharingPro.IsSuccess, Is.True);
    }

    [Test]
    public async Task FreeWorkspace_CannotCreateSecondWorkspace()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var service = new PlanService(database.Context);

        // Act
        var result = await service.EnsureCanCreateWorkspaceAsync(seeded.Facilitator.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.Forbidden));
    }

    [Test]
    public async Task ProWorkspace_CanCreateAdditionalWorkspace()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, plan: WorkspacePlan.Pro);
        var service = new PlanService(database.Context);

        // Act
        var result = await service.EnsureCanCreateWorkspaceAsync(seeded.Facilitator.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public async Task FreeWorkspace_BlocksSecondTeam()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var service = new PlanService(database.Context);

        // Act
        var result = await service.EnsureCanCreateTeamAsync(seeded.Workspace.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.Forbidden));
    }

    [Test]
    public async Task FreeWorkspace_AllowsTeamWhenNoneExist()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        database.Context.Teams.Remove(seeded.Team);
        await database.Context.SaveChangesAsync();
        var service = new PlanService(database.Context);

        // Act
        var result = await service.EnsureCanCreateTeamAsync(seeded.Workspace.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public async Task FreeWorkspace_BlocksMembersAtEight()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var db = database.Context;
        for (var i = 0; i < 7; i++)
        {
            var user = new User($"member{i}@test.local", $"Member {i}", null, "Dev", $"member{i}@test.local");
            await db.Users.AddAsync(user);
            await db.WorkspaceMembers.AddAsync(new WorkspaceMember(seeded.Workspace.Id, user.Id, WorkspaceRole.Member));
        }

        await db.SaveChangesAsync();
        var service = new PlanService(db);

        // Act
        var result = await service.EnsureCanAddMemberAsync(seeded.Workspace.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.Forbidden));
    }

    [Test]
    public async Task FreeWorkspace_AllowsMemberBelowLimit()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var db = database.Context;
        for (var i = 0; i < 6; i++)
        {
            var user = new User($"member{i}@test.local", $"Member {i}", null, "Dev", $"member{i}@test.local");
            await db.Users.AddAsync(user);
            await db.WorkspaceMembers.AddAsync(new WorkspaceMember(seeded.Workspace.Id, user.Id, WorkspaceRole.Member));
        }

        await db.SaveChangesAsync();
        var service = new PlanService(db);

        // Act
        var result = await service.EnsureCanAddMemberAsync(seeded.Workspace.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public async Task FreeWorkspace_BlocksParticipantsAtEight()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting);
        for (var i = 0; i < 7; i++)
        {
            await TestData.AddParticipantAsync(database, seeded, $"Guest {i}", isAnonymous: i % 2 == 0);
        }

        var service = new PlanService(database.Context);

        // Act
        var blocked = await service.EnsureCanAddParticipantAsync(seeded.Workspace.Id, seeded.Retrospective.Id);
        database.Context.Participants.Remove(database.Context.Participants.First(p => p.Id != seeded.FacilitatorParticipant.Id));
        await database.Context.SaveChangesAsync();
        var allowed = await service.EnsureCanAddParticipantAsync(seeded.Workspace.Id, seeded.Retrospective.Id);

        // Assert
        Assert.That(blocked.IsSuccess, Is.False);
        Assert.That(blocked.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(blocked.Message, Does.Contain("8 participants"));
        Assert.That(allowed.IsSuccess, Is.True);
    }

    [Test]
    public async Task ProWorkspace_AllowsParticipantsBeyondEight()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, RetrospectiveStatus.Collecting, plan: WorkspacePlan.Pro);
        for (var i = 0; i < 10; i++)
        {
            await TestData.AddParticipantAsync(database, seeded, $"Guest {i}", isAnonymous: false);
        }

        var service = new PlanService(database.Context);

        // Act
        var result = await service.EnsureCanAddParticipantAsync(seeded.Workspace.Id, seeded.Retrospective.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public async Task TemplatesAndExports_AreEnforcedByPlan()
    {
        // Arrange
        using var database = new TestDatabase();
        var service = new PlanService(database.Context);

        // Act
        var freeClassic = await service.EnsureTemplateAllowedAsync(WorkspacePlan.Free, RetrospectiveTemplate.Classic);
        var freeFourLs = await service.EnsureTemplateAllowedAsync(WorkspacePlan.Free, RetrospectiveTemplate.FourLs);
        var proFourLs = await service.EnsureTemplateAllowedAsync(WorkspacePlan.Pro, RetrospectiveTemplate.FourLs);
        var freeMarkdown = await service.EnsureExportAllowedAsync(WorkspacePlan.Free, ExportFormat.Markdown);
        var freeCsv = await service.EnsureExportAllowedAsync(WorkspacePlan.Free, ExportFormat.Csv);
        var proCsv = await service.EnsureExportAllowedAsync(WorkspacePlan.Pro, ExportFormat.Csv);

        // Assert
        Assert.That(freeClassic.IsSuccess, Is.True);
        Assert.That(freeFourLs.IsSuccess, Is.False);
        Assert.That(proFourLs.IsSuccess, Is.True);
        Assert.That(freeMarkdown.IsSuccess, Is.True);
        Assert.That(freeCsv.IsSuccess, Is.False);
        Assert.That(proCsv.IsSuccess, Is.True);
    }

    [Test]
    public async Task CustomColumns_AreAllowedOnlyOnProPlan()
    {
        // Arrange
        using var database = new TestDatabase();
        var service = new PlanService(database.Context);

        // Act
        var free = await service.EnsureCustomColumnsAllowedAsync(WorkspacePlan.Free);
        var pro = await service.EnsureCustomColumnsAllowedAsync(WorkspacePlan.Pro);

        // Assert
        Assert.That(free.IsSuccess, Is.False);
        Assert.That(free.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(free.Message, Does.Contain("Pro plan"));
        Assert.That(pro.IsSuccess, Is.True);
    }

    [Test]
    public async Task HistoryCutoff_IsOnlyAppliedToFreePlan()
    {
        // Arrange
        using var database = new TestDatabase();
        var service = new PlanService(database.Context);

        // Act
        var freeCutoff = await service.GetHistoryCutoffAsync(WorkspacePlan.Free);
        var proCutoff = await service.GetHistoryCutoffAsync(WorkspacePlan.Pro);

        // Assert
        Assert.That(freeCutoff, Is.Not.Null);
        Assert.That(proCutoff, Is.Null);
    }
}
