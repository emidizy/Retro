using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using Retro.Application.Common;
using Retro.Application.Workspaces.Dtos;
using Retro.Application.Workspaces.Services;
using Retro.Domain.Workspaces.Enums;

namespace Retro.UnitTests.Workspaces.Services;

public class WorkspaceServiceTests
{
    [Test]
    public async Task ListWorkspaces_ReturnsMembershipSummaries()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var service = CreateService(database);

        // Act
        var result = await service.ListWorkspacesAsync(seeded.Facilitator.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data, Has.Count.EqualTo(1));
        Assert.That(result.Data![0].Role, Is.EqualTo(WorkspaceRole.Owner));
        Assert.That(result.Data[0].MemberCount, Is.EqualTo(1));
        Assert.That(result.Data[0].TeamCount, Is.EqualTo(1));
    }

    [Test]
    public async Task CreateWorkspace_RejectsBlankName()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, plan: WorkspacePlan.Pro);
        var service = CreateService(database);

        // Act
        var result = await service.CreateWorkspaceAsync(seeded.Facilitator.Id, new CreateWorkspaceRequest { Name = " " });

        // Assert
        Assert.That(result.IsSuccess, Is.False);
    }

    [Test]
    public async Task CreateWorkspace_FreePlanBlocksSecondWorkspace()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var service = CreateService(database);

        // Act
        var result = await service.CreateWorkspaceAsync(
            seeded.Facilitator.Id,
            new CreateWorkspaceRequest { Name = "Another Workspace" });

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResultError.Forbidden));
    }

    [Test]
    public async Task CreateWorkspace_ProPlanCreatesWorkspaceAndOwnerMembership()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, plan: WorkspacePlan.Pro);
        var service = CreateService(database);

        // Act
        var result = await service.CreateWorkspaceAsync(
            seeded.Facilitator.Id,
            new CreateWorkspaceRequest { Name = "Second Workspace" });

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data!.Role, Is.EqualTo(WorkspaceRole.Owner));
        Assert.That(await database.Context.Workspaces.CountAsync(w => w.OwnerUserId == seeded.Facilitator.Id), Is.EqualTo(2));
        Assert.That(
            await database.Context.WorkspaceMembers.AnyAsync(m => m.UserId == seeded.Facilitator.Id && m.WorkspaceId == result.Data.Id),
            Is.True);
    }

    [Test]
    public async Task GetWorkspace_ReturnsWorkspaceOnlyForMembers()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var outsider = await TestData.AddUserAsync(database, "outsider@test.local", "Outsider");
        var service = CreateService(database);

        // Act
        var found = await service.GetWorkspaceAsync(seeded.Facilitator.Id, seeded.Workspace.Id);
        var denied = await service.GetWorkspaceAsync(outsider.Id, seeded.Workspace.Id);

        // Assert
        Assert.That(found.IsSuccess, Is.True);
        Assert.That(found.Data!.TeamCount, Is.EqualTo(1));
        Assert.That(denied.IsSuccess, Is.False);
        Assert.That(denied.Error, Is.EqualTo(ResultError.NotFound));
    }

    [Test]
    public async Task GetMembers_ReturnsMembersAndRequiresMembership()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var member = await TestData.AddUserAsync(database, "member@test.local", "Member");
        await TestData.AddWorkspaceMemberAsync(database, seeded, member);
        var outsider = await TestData.AddUserAsync(database, "outsider@test.local", "Outsider");
        var service = CreateService(database);

        // Act
        var result = await service.GetMembersAsync(seeded.Facilitator.Id, seeded.Workspace.Id);
        var denied = await service.GetMembersAsync(outsider.Id, seeded.Workspace.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data!.Items, Has.Count.EqualTo(2));
        Assert.That(result.Data.Items.Single(m => m.DisplayName == "Member").Email, Is.EqualTo("member@test.local"));
        Assert.That(denied.IsSuccess, Is.False);
        Assert.That(denied.Error, Is.EqualTo(ResultError.NotFound));
    }

    [Test]
    public async Task GetMembers_HidesOtherEmailsFromRegularMembers()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var member = await TestData.AddUserAsync(database, "member@test.local", "Member");
        var other = await TestData.AddUserAsync(database, "other@test.local", "Other");
        await TestData.AddWorkspaceMemberAsync(database, seeded, member);
        await TestData.AddWorkspaceMemberAsync(database, seeded, other);
        var service = CreateService(database);

        // Act
        var result = await service.GetMembersAsync(member.Id, seeded.Workspace.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data!.Items.Single(m => m.DisplayName == "Member").Email, Is.EqualTo("member@test.local"));
        Assert.That(result.Data.Items.Single(m => m.DisplayName == "Other").Email, Is.Null);
        Assert.That(result.Data.Items.Single(m => m.DisplayName == "Facilitator").Email, Is.Null);
    }

    [Test]
    public async Task GetMembers_PagesAndSearchesByNameAndEmail()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var member = await TestData.AddUserAsync(database, "alice@test.local", "Alice");
        var other = await TestData.AddUserAsync(database, "bob@test.local", "Bob");
        await TestData.AddWorkspaceMemberAsync(database, seeded, member);
        await TestData.AddWorkspaceMemberAsync(database, seeded, other);
        var service = CreateService(database);

        // Act
        var firstPage = await service.GetMembersAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            page: 1,
            pageSize: 1);
        var secondPage = await service.GetMembersAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            page: 2,
            pageSize: 1);
        var byName = await service.GetMembersAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            search: "alice");
        var byEmail = await service.GetMembersAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            search: "bob@test");

        // Assert
        Assert.That(firstPage.IsSuccess, Is.True);
        Assert.That(firstPage.Data!.Items, Has.Count.EqualTo(1));
        Assert.That(firstPage.Data.TotalCount, Is.EqualTo(3));
        Assert.That(firstPage.Data.TotalPages, Is.EqualTo(3));
        Assert.That(firstPage.Data.HasNextPage, Is.True);
        Assert.That(secondPage.IsSuccess, Is.True);
        Assert.That(secondPage.Data!.Page, Is.EqualTo(2));
        Assert.That(secondPage.Data.Items, Has.Count.EqualTo(1));
        Assert.That(byName.IsSuccess, Is.True);
        Assert.That(byName.Data!.Items.Select(m => m.DisplayName), Is.EquivalentTo(new[] { "Alice" }));
        Assert.That(byEmail.IsSuccess, Is.True);
        Assert.That(byEmail.Data!.Items.Select(m => m.DisplayName), Is.EquivalentTo(new[] { "Bob" }));
    }

    [Test]
    public async Task GetMembers_SearchingByEmailDoesNotRevealEmailsToRegularMembers()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var member = await TestData.AddUserAsync(database, "alice@test.local", "Alice");
        var other = await TestData.AddUserAsync(database, "bob@test.local", "Bob");
        await TestData.AddWorkspaceMemberAsync(database, seeded, member);
        await TestData.AddWorkspaceMemberAsync(database, seeded, other);
        var service = CreateService(database);

        // Act
        var result = await service.GetMembersAsync(member.Id, seeded.Workspace.Id, search: "bob@test");

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data!.Items, Is.Empty);
    }

    [Test]
    public async Task AddMember_ValidatesAdminRoleOwnerRoleAndDuplicates()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, plan: WorkspacePlan.Pro);
        var member = await TestData.AddUserAsync(database, "member@test.local", "Member");
        await TestData.AddWorkspaceMemberAsync(database, seeded, member);
        var target = await TestData.AddUserAsync(database, "target@test.local", "Target");
        var service = CreateService(database);

        // Act
        var nonAdmin = await service.AddMemberAsync(
            member.Id,
            seeded.Workspace.Id,
            new AddWorkspaceMemberRequest { Email = target.Email, Role = WorkspaceRole.Member });
        var ownerAssignment = await service.AddMemberAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            new AddWorkspaceMemberRequest { Email = target.Email, Role = WorkspaceRole.Owner });
        var missingUser = await service.AddMemberAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            new AddWorkspaceMemberRequest { Email = "missing@test.local", Role = WorkspaceRole.Member });
        var duplicate = await service.AddMemberAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            new AddWorkspaceMemberRequest { Email = seeded.Facilitator.Email, Role = WorkspaceRole.Member });
        var success = await service.AddMemberAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            new AddWorkspaceMemberRequest { Email = target.Email, Role = WorkspaceRole.Admin });

        // Assert
        Assert.That(nonAdmin.IsSuccess, Is.False);
        Assert.That(nonAdmin.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(ownerAssignment.IsSuccess, Is.False);
        Assert.That(missingUser.IsSuccess, Is.False);
        Assert.That(missingUser.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(duplicate.IsSuccess, Is.False);
        Assert.That(duplicate.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(missingUser.Message, Is.EqualTo(duplicate.Message));
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(success.Data!.Role, Is.EqualTo(WorkspaceRole.Admin));
    }

    [Test]
    public async Task RemoveMember_RemovesMembersAndProtectsOwner()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, plan: WorkspacePlan.Pro);
        var member = await TestData.AddUserAsync(database, "member@test.local", "Member");
        var membership = await TestData.AddWorkspaceMemberAsync(database, seeded, member);
        var ownerMembership = await database.Context.WorkspaceMembers
            .SingleAsync(m => m.WorkspaceId == seeded.Workspace.Id && m.UserId == seeded.Facilitator.Id);
        var service = CreateService(database);

        // Act
        var removeOwner = await service.RemoveMemberAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            ownerMembership.Id);
        var removeMissing = await service.RemoveMemberAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            Guid.NewGuid());
        var removeMember = await service.RemoveMemberAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            membership.Id);

        // Assert
        Assert.That(removeOwner.IsSuccess, Is.False);
        Assert.That(removeMissing.IsSuccess, Is.False);
        Assert.That(removeMissing.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(removeMember.IsSuccess, Is.True);
        Assert.That(await database.Context.WorkspaceMembers.AnyAsync(m => m.Id == membership.Id), Is.False);
    }

    [Test]
    public async Task RemoveMember_AdminCannotRemoveSelf()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, plan: WorkspacePlan.Pro);
        var admin = await TestData.AddUserAsync(database, "admin@test.local", "Admin");
        var adminMembership = await TestData.AddWorkspaceMemberAsync(database, seeded, admin, WorkspaceRole.Admin);
        var service = CreateService(database);

        // Act
        var removeSelf = await service.RemoveMemberAsync(admin.Id, seeded.Workspace.Id, adminMembership.Id);

        // Assert
        Assert.That(removeSelf.IsSuccess, Is.False);
        Assert.That(removeSelf.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(await database.Context.WorkspaceMembers.AnyAsync(m => m.Id == adminMembership.Id), Is.True);
    }

    [Test]
    public async Task UpdatePlan_OnlyOwnerCanChangePlan()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var admin = await TestData.AddUserAsync(database, "admin@test.local", "Admin");
        await TestData.AddWorkspaceMemberAsync(database, seeded, admin, WorkspaceRole.Admin);
        var service = CreateService(database);

        // Act
        var denied = await service.UpdatePlanAsync(
            admin.Id,
            seeded.Workspace.Id,
            new UpdateWorkspacePlanRequest { Plan = WorkspacePlan.Pro });
        var success = await service.UpdatePlanAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            new UpdateWorkspacePlanRequest { Plan = WorkspacePlan.Pro });

        // Assert
        Assert.That(denied.IsSuccess, Is.False);
        Assert.That(denied.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(success.Data!.Plan, Is.EqualTo(WorkspacePlan.Pro));
        Assert.That((await database.Context.Workspaces.FindAsync(seeded.Workspace.Id))!.Plan, Is.EqualTo(WorkspacePlan.Pro));
    }

    [Test]
    public async Task UpdateWorkspace_AllowsOwnerAndAdminButNotMemberOrBlankName()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var admin = await TestData.AddUserAsync(database, "admin@test.local", "Admin");
        var member = await TestData.AddUserAsync(database, "member@test.local", "Member");
        await TestData.AddWorkspaceMemberAsync(database, seeded, admin, WorkspaceRole.Admin);
        await TestData.AddWorkspaceMemberAsync(database, seeded, member, WorkspaceRole.Member);
        var service = CreateService(database);

        // Act
        var adminResult = await service.UpdateWorkspaceAsync(
            admin.Id,
            seeded.Workspace.Id,
            new UpdateWorkspaceRequest { Name = "  Renamed by admin  " });
        var ownerResult = await service.UpdateWorkspaceAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            new UpdateWorkspaceRequest { Name = "Owner workspace" });
        var memberResult = await service.UpdateWorkspaceAsync(
            member.Id,
            seeded.Workspace.Id,
            new UpdateWorkspaceRequest { Name = "Member rename" });
        var blankResult = await service.UpdateWorkspaceAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            new UpdateWorkspaceRequest { Name = "   " });

        // Assert
        Assert.That(adminResult.IsSuccess, Is.True);
        Assert.That(adminResult.Data!.Name, Is.EqualTo("Renamed by admin"));
        Assert.That(ownerResult.IsSuccess, Is.True);
        Assert.That(ownerResult.Data!.Name, Is.EqualTo("Owner workspace"));
        Assert.That(memberResult.IsSuccess, Is.False);
        Assert.That(memberResult.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(blankResult.IsSuccess, Is.False);
        Assert.That((await database.Context.Workspaces.FindAsync(seeded.Workspace.Id))!.Name, Is.EqualTo("Owner workspace"));
    }

    [Test]
    public async Task DeleteWorkspace_OnlyOwnerCanDelete()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var admin = await TestData.AddUserAsync(database, "admin@test.local", "Admin");
        var member = await TestData.AddUserAsync(database, "member@test.local", "Member");
        var outsider = await TestData.AddUserAsync(database, "outsider@test.local", "Outsider");
        await TestData.AddWorkspaceMemberAsync(database, seeded, admin, WorkspaceRole.Admin);
        await TestData.AddWorkspaceMemberAsync(database, seeded, member, WorkspaceRole.Member);
        var service = CreateService(database);

        // Act
        var adminDenied = await service.DeleteWorkspaceAsync(admin.Id, seeded.Workspace.Id);
        var memberDenied = await service.DeleteWorkspaceAsync(member.Id, seeded.Workspace.Id);
        var outsiderMissing = await service.DeleteWorkspaceAsync(outsider.Id, seeded.Workspace.Id);
        var missing = await service.DeleteWorkspaceAsync(seeded.Facilitator.Id, Guid.NewGuid());
        var success = await service.DeleteWorkspaceAsync(seeded.Facilitator.Id, seeded.Workspace.Id);

        // Assert
        Assert.That(adminDenied.IsSuccess, Is.False);
        Assert.That(adminDenied.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(memberDenied.IsSuccess, Is.False);
        Assert.That(memberDenied.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(outsiderMissing.IsSuccess, Is.False);
        Assert.That(outsiderMissing.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(missing.IsSuccess, Is.False);
        Assert.That(missing.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(await database.Context.Workspaces.AnyAsync(w => w.Id == seeded.Workspace.Id), Is.False);
    }

    [Test]
    public async Task FindAndAdminHelpers_BehaveByRoleAndMembership()
    {
        // Arrange
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database);
        var admin = await TestData.AddUserAsync(database, "admin@test.local", "Admin");
        var member = await TestData.AddUserAsync(database, "member@test.local", "Member");
        var outsider = await TestData.AddUserAsync(database, "outsider@test.local", "Outsider");
        await TestData.AddWorkspaceMemberAsync(database, seeded, admin, WorkspaceRole.Admin);
        await TestData.AddWorkspaceMemberAsync(database, seeded, member, WorkspaceRole.Member);
        var service = CreateService(database);

        // Act
        var membership = await service.FindMembershipAsync(seeded.Facilitator.Id, seeded.Workspace.Id);
        var workspace = await service.FindWorkspaceAsync(seeded.Workspace.Id);
        var adminResult = await service.EnsureAdminAsync(admin.Id, seeded.Workspace.Id);
        var memberResult = await service.EnsureAdminAsync(member.Id, seeded.Workspace.Id);
        var outsiderResult = await service.EnsureAdminAsync(outsider.Id, seeded.Workspace.Id);

        // Assert
        Assert.That(membership, Is.Not.Null);
        Assert.That(workspace, Is.Not.Null);
        Assert.That(adminResult.IsSuccess, Is.True);
        Assert.That(memberResult.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(outsiderResult.Error, Is.EqualTo(ResultError.NotFound));
    }

    private static WorkspaceService CreateService(TestDatabase database)
        => new(
            database.Context,
            new PlanService(database.Context),
            NullLogger<WorkspaceService>.Instance,
            NoopRetroMetrics.Instance);
}
