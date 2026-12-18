using NUnit.Framework;
using Retro.Application.Common;
using Retro.Application.Summaries.Dtos;
using Retro.Application.Workspaces.Services;
using Retro.Domain.Identity.Entities;
using Retro.Domain.Retrospectives.Enums;
using Retro.Domain.Workspaces.Entities;
using Retro.Domain.Workspaces.Enums;

namespace Retro.UnitTests;

public class PlanServiceTests
{
    [Test]
    public async Task FreeWorkspace_CannotCreateSecondWorkspace()
    {
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var service = new PlanService(database.Context);

        var result = await service.EnsureCanCreateWorkspaceAsync(seeded.Facilitator.Id);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.Forbidden));
    }

    [Test]
    public async Task ProWorkspace_CanCreateAdditionalWorkspace()
    {
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, plan: WorkspacePlan.Pro);
        var service = new PlanService(database.Context);

        var result = await service.EnsureCanCreateWorkspaceAsync(seeded.Facilitator.Id);

        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public async Task FreeWorkspace_AllowsOnlyOneTeam()
    {
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var service = new PlanService(database.Context);

        var blocked = await service.EnsureCanCreateTeamAsync(seeded.Workspace.Id);
        Assert.That(blocked.IsSuccess, Is.False);
        Assert.That(blocked.Error, Is.EqualTo(ResultError.Forbidden));

        database.Context.Teams.Remove(seeded.Team);
        await database.Context.SaveChangesAsync();

        var allowed = await service.EnsureCanCreateTeamAsync(seeded.Workspace.Id);
        Assert.That(allowed.IsSuccess, Is.True);
    }

    [Test]
    public async Task FreeWorkspace_LimitsMembersToEight()
    {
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

        var atLimit = await service.EnsureCanAddMemberAsync(seeded.Workspace.Id);
        Assert.That(atLimit.IsSuccess, Is.False);
        Assert.That(atLimit.Error, Is.EqualTo(ResultError.Forbidden));

        db.WorkspaceMembers.Remove(db.WorkspaceMembers.First(m => m.Role == WorkspaceRole.Member));
        await db.SaveChangesAsync();

        var belowLimit = await service.EnsureCanAddMemberAsync(seeded.Workspace.Id);
        Assert.That(belowLimit.IsSuccess, Is.True);
    }

    [Test]
    public async Task TemplatesAndExports_AreEnforcedByPlan()
    {
        using var database = new TestDatabase();
        var service = new PlanService(database.Context);

        Assert.That((await service.EnsureTemplateAllowedAsync(WorkspacePlan.Free, RetrospectiveTemplate.Classic)).IsSuccess, Is.True);
        Assert.That((await service.EnsureTemplateAllowedAsync(WorkspacePlan.Free, RetrospectiveTemplate.FourLs)).IsSuccess, Is.False);
        Assert.That((await service.EnsureTemplateAllowedAsync(WorkspacePlan.Pro, RetrospectiveTemplate.FourLs)).IsSuccess, Is.True);

        Assert.That((await service.EnsureExportAllowedAsync(WorkspacePlan.Free, ExportFormat.Markdown)).IsSuccess, Is.True);
        Assert.That((await service.EnsureExportAllowedAsync(WorkspacePlan.Free, ExportFormat.Csv)).IsSuccess, Is.False);
        Assert.That((await service.EnsureExportAllowedAsync(WorkspacePlan.Pro, ExportFormat.Csv)).IsSuccess, Is.True);
    }

    [Test]
    public async Task HistoryCutoff_IsOnlyAppliedToFreePlan()
    {
        using var database = new TestDatabase();
        var service = new PlanService(database.Context);

        Assert.That(await service.GetHistoryCutoffAsync(WorkspacePlan.Free), Is.Not.Null);
        Assert.That(await service.GetHistoryCutoffAsync(WorkspacePlan.Pro), Is.Null);
    }
}
