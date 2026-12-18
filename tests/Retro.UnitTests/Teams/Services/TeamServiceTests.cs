using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using Retro.Application.Common;
using Retro.Application.Teams.Dtos;
using Retro.Application.Teams.Services;
using Retro.Application.Workspaces.Services;
using Retro.Domain.Workspaces.Enums;

namespace Retro.UnitTests.Teams.Services;

public class TeamServiceTests
{
    [Test]
    public async Task ListTeams_ReturnsTeamsForWorkspaceMember()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var service = CreateService(database);

        // Act
        var result = await service.ListTeamsAsync(seeded.Facilitator.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data, Has.Count.EqualTo(1));
        Assert.That(result.Data![0].Name, Is.EqualTo("Test Team"));
        Assert.That(result.Data[0].WorkspaceName, Is.EqualTo("Test Workspace"));
    }

    [Test]
    public async Task CreateTeam_ValidatesNameAdminAndPlanLimit()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var member = await TestData.AddUserAsync(database, "member@test.local", "Member");
        await TestData.AddWorkspaceMemberAsync(database, seeded, member, WorkspaceRole.Member);
        var outsider = await TestData.AddUserAsync(database, "outsider@test.local", "Outsider");
        var service = CreateService(database);

        // Act
        var blank = await service.CreateTeamAsync(seeded.Facilitator.Id, new CreateTeamRequest { WorkspaceId = seeded.Workspace.Id, Name = " " });
        var nonMember = await service.CreateTeamAsync(outsider.Id, new CreateTeamRequest { WorkspaceId = seeded.Workspace.Id, Name = "Team" });
        var nonAdmin = await service.CreateTeamAsync(member.Id, new CreateTeamRequest { WorkspaceId = seeded.Workspace.Id, Name = "Team" });
        var planBlocked = await service.CreateTeamAsync(seeded.Facilitator.Id, new CreateTeamRequest { WorkspaceId = seeded.Workspace.Id, Name = "Second Team" });

        // Assert
        Assert.That(blank.IsSuccess, Is.False);
        Assert.That(nonMember.IsSuccess, Is.False);
        Assert.That(nonMember.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(nonAdmin.IsSuccess, Is.False);
        Assert.That(nonAdmin.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(planBlocked.IsSuccess, Is.False);
        Assert.That(planBlocked.Error, Is.EqualTo(ResultError.Forbidden));
    }

    [Test]
    public async Task CreateTeam_ProPlanCreatesTeam()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, plan: WorkspacePlan.Pro);
        var service = CreateService(database);

        // Act
        var result = await service.CreateTeamAsync(
            seeded.Facilitator.Id,
            new CreateTeamRequest { WorkspaceId = seeded.Workspace.Id, Name = "Second Team" });

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data!.Name, Is.EqualTo("Second Team"));
        Assert.That(result.Data.WorkspacePlan, Is.EqualTo(WorkspacePlan.Pro));
        Assert.That(database.Context.Teams.Count(t => t.WorkspaceId == seeded.Workspace.Id), Is.EqualTo(2));
    }

    [Test]
    public async Task GetTeam_ReturnsOnlyForWorkspaceMembers()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var outsider = await TestData.AddUserAsync(database, "outsider@test.local", "Outsider");
        var service = CreateService(database);

        // Act
        var found = await service.GetTeamAsync(seeded.Facilitator.Id, seeded.Team.Id);
        var denied = await service.GetTeamAsync(outsider.Id, seeded.Team.Id);
        var missing = await service.GetTeamAsync(seeded.Facilitator.Id, Guid.NewGuid());

        // Assert
        Assert.That(found.IsSuccess, Is.True);
        Assert.That(found.Data!.Id, Is.EqualTo(seeded.Team.Id));
        Assert.That(denied.IsSuccess, Is.False);
        Assert.That(denied.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(missing.IsSuccess, Is.False);
        Assert.That(missing.Error, Is.EqualTo(ResultError.NotFound));
    }

    [Test]
    public async Task UpdateTeam_ValidatesNameAdminAndExistingTeam()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var member = await TestData.AddUserAsync(database, "member@test.local", "Member");
        await TestData.AddWorkspaceMemberAsync(database, seeded, member, WorkspaceRole.Member);
        var service = CreateService(database);

        // Act
        var blank = await service.UpdateTeamAsync(seeded.Facilitator.Id, seeded.Team.Id, new UpdateTeamRequest { Name = " " });
        var missing = await service.UpdateTeamAsync(seeded.Facilitator.Id, Guid.NewGuid(), new UpdateTeamRequest { Name = "Renamed" });
        var nonAdmin = await service.UpdateTeamAsync(member.Id, seeded.Team.Id, new UpdateTeamRequest { Name = "Renamed" });
        var success = await service.UpdateTeamAsync(seeded.Facilitator.Id, seeded.Team.Id, new UpdateTeamRequest { Name = "Renamed" });

        // Assert
        Assert.That(blank.IsSuccess, Is.False);
        Assert.That(missing.IsSuccess, Is.False);
        Assert.That(missing.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(nonAdmin.IsSuccess, Is.False);
        Assert.That(nonAdmin.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(success.Data!.Name, Is.EqualTo("Renamed"));
    }

    [Test]
    public async Task DeleteTeam_ValidatesAdminAndRemovesTeam()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var member = await TestData.AddUserAsync(database, "member@test.local", "Member");
        await TestData.AddWorkspaceMemberAsync(database, seeded, member, WorkspaceRole.Member);
        var service = CreateService(database);

        // Act
        var missing = await service.DeleteTeamAsync(seeded.Facilitator.Id, Guid.NewGuid());
        var nonAdmin = await service.DeleteTeamAsync(member.Id, seeded.Team.Id);
        var success = await service.DeleteTeamAsync(seeded.Facilitator.Id, seeded.Team.Id);

        // Assert
        Assert.That(missing.IsSuccess, Is.False);
        Assert.That(missing.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(nonAdmin.IsSuccess, Is.False);
        Assert.That(nonAdmin.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(database.Context.Teams.Any(t => t.Id == seeded.Team.Id), Is.False);
    }

    private static TeamService CreateService(TestDatabase database)
    {
        var planService = new PlanService(database.Context);
        var workspaceService = new WorkspaceService(
            database.Context,
            planService,
            NullLogger<WorkspaceService>.Instance,
            NoopRetroMetrics.Instance);
        return new TeamService(
            database.Context,
            workspaceService,
            new TeamAccessService(database.Context),
            planService,
            NoopRetroMetrics.Instance);
    }
}
