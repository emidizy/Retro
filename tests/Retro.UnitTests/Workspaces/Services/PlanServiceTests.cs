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
    public void TemplatesAndExports_AreEnforcedByPlan()
    {
        // Arrange
        var service = new PlanService(null!);

        // Act
        var freeClassic = service.EnsureTemplateAllowed(WorkspacePlan.Free, RetrospectiveTemplate.Classic);
        var freeFourLs = service.EnsureTemplateAllowed(WorkspacePlan.Free, RetrospectiveTemplate.FourLs);
        var proFourLs = service.EnsureTemplateAllowed(WorkspacePlan.Pro, RetrospectiveTemplate.FourLs);
        var freeMarkdown = service.EnsureExportAllowed(WorkspacePlan.Free, ExportFormat.Markdown);
        var freeCsv = service.EnsureExportAllowed(WorkspacePlan.Free, ExportFormat.Csv);
        var proCsv = service.EnsureExportAllowed(WorkspacePlan.Pro, ExportFormat.Csv);

        // Assert
        Assert.That(freeClassic.IsSuccess, Is.True);
        Assert.That(freeFourLs.IsSuccess, Is.False);
        Assert.That(proFourLs.IsSuccess, Is.True);
        Assert.That(freeMarkdown.IsSuccess, Is.True);
        Assert.That(freeCsv.IsSuccess, Is.False);
        Assert.That(proCsv.IsSuccess, Is.True);
    }

    [Test]
    public void CustomColumns_AreAllowedOnlyOnProPlan()
    {
        // Arrange
        var service = new PlanService(null!);

        // Act
        var free = service.EnsureCustomColumnsAllowed(WorkspacePlan.Free);
        var pro = service.EnsureCustomColumnsAllowed(WorkspacePlan.Pro);

        // Assert
        Assert.That(free.IsSuccess, Is.False);
        Assert.That(free.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(free.Message, Does.Contain("Pro plan"));
        Assert.That(pro.IsSuccess, Is.True);
    }

    [Test]
    public void HistoryCutoff_IsOnlyAppliedToFreePlan()
    {
        // Arrange
        var service = new PlanService(null!);

        // Act
        var freeCutoff = service.GetHistoryCutoff(WorkspacePlan.Free);
        var proCutoff = service.GetHistoryCutoff(WorkspacePlan.Pro);

        // Assert
        Assert.That(freeCutoff, Is.Not.Null);
        Assert.That(proCutoff, Is.Null);
    }
}
