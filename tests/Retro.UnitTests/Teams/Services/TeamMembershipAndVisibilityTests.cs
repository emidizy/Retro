using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Retro.Application.Common;
using Retro.Application.Notifications.Options;
using Retro.Application.Outbox.Services;
using Retro.Application.Teams.Services;
using Retro.Application.Workspaces.Dtos;
using Retro.Application.Workspaces.Services;
using Retro.Domain.Teams.Entities;
using Retro.Domain.Workspaces.Entities;
using Retro.Domain.Workspaces.Enums;

namespace Retro.UnitTests.Teams.Services;

[TestFixture]
public sealed class TeamMembershipAndVisibilityTests
{
    [Test]
    public async Task Invitation_WithSelectedTeams_RequiresValidTeamsAndPersistsOnAccept()
    {
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, plan: WorkspacePlan.Pro);
        var secondTeam = new Team(seeded.Workspace.Id, "Second Team");
        await database.Context.Teams.AddAsync(secondTeam);
        await database.Context.SaveChangesAsync();
        var target = await TestData.AddUserAsync(database, "selected@test.local", "Selected");
        var invalidTarget = await TestData.AddUserAsync(database, "invalid@test.local", "Invalid");
        var missingTarget = await TestData.AddUserAsync(database, "missing@test.local", "Missing");
        var service = CreateInvitationService(database);

        var success = await service.CreateAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            new CreateWorkspaceInvitationRequest
            {
                Email = target.Email,
                Role = WorkspaceRole.Member,
                TeamAccessScope = TeamAccessScope.SelectedTeams,
                TeamIds = [seeded.Team.Id]
            });

        Assert.That(success.IsSuccess, Is.True, success.Message);
        Assert.That(success.Data!.TeamAccessScope, Is.EqualTo(TeamAccessScope.SelectedTeams));
        Assert.That(success.Data!.TeamIds, Is.EqualTo(new[] { seeded.Team.Id }));
        Assert.That(success.Data!.EmailSent, Is.True);
        Assert.That(success.Data!.InviteLink, Does.Contain("/invite/"));
        Assert.That(database.Context.OutboxMessages.Count(), Is.EqualTo(1));

        var token = success.Data!.InviteLink!.Split("/invite/")[1];
        var mismatchPreview = await service.GetPreviewAsync(invalidTarget.Id, token);
        var matchedPreview = await service.GetPreviewAsync(target.Id, token);
        Assert.That(mismatchPreview.IsSuccess, Is.True);
        Assert.That(mismatchPreview.Data!.EmailMatches, Is.False);
        Assert.That(mismatchPreview.Data!.Email, Is.Null);
        Assert.That(matchedPreview.IsSuccess, Is.True);
        Assert.That(matchedPreview.Data!.EmailMatches, Is.True);
        Assert.That(matchedPreview.Data!.Email, Is.EqualTo(target.Email));

        var wrongUser = await service.AcceptAsync(invalidTarget.Id, token);
        Assert.That(wrongUser.IsSuccess, Is.False);
        Assert.That(wrongUser.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(wrongUser.Message, Does.Not.Contain(target.Email));

        var accepted = await service.AcceptAsync(target.Id, token);
        Assert.That(accepted.IsSuccess, Is.True, accepted.Message);
        var membership = await database.Context.WorkspaceMembers
            .SingleAsync(m => m.WorkspaceId == seeded.Workspace.Id && m.UserId == target.Id);
        Assert.That(membership.TeamAccessScope, Is.EqualTo(TeamAccessScope.SelectedTeams));
        var persisted = await database.Context.TeamMembers
            .SingleOrDefaultAsync(tm => tm.UserId == target.Id && tm.TeamId == seeded.Team.Id);
        Assert.That(persisted, Is.Not.Null);

        var missingTeam = await service.CreateAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            new CreateWorkspaceInvitationRequest
            {
                Email = missingTarget.Email,
                Role = WorkspaceRole.Member,
                TeamAccessScope = TeamAccessScope.SelectedTeams,
                TeamIds = []
            });
        Assert.That(missingTeam.IsSuccess, Is.False);

        var invalidTeam = await service.CreateAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            new CreateWorkspaceInvitationRequest
            {
                Email = invalidTarget.Email,
                Role = WorkspaceRole.Member,
                TeamAccessScope = TeamAccessScope.SelectedTeams,
                TeamIds = [Guid.NewGuid()]
            });
        Assert.That(invalidTeam.IsSuccess, Is.False);
        Assert.That(invalidTeam.Error, Is.EqualTo(ResultError.Invalid));

        var duplicatePending = await service.CreateAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            new CreateWorkspaceInvitationRequest
            {
                Email = invalidTarget.Email,
                Role = WorkspaceRole.Admin
            });
        Assert.That(duplicatePending.IsSuccess, Is.True);
        var secondDuplicate = await service.CreateAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            new CreateWorkspaceInvitationRequest
            {
                Email = invalidTarget.Email,
                Role = WorkspaceRole.Member,
                TeamAccessScope = TeamAccessScope.AllTeams
            });
        Assert.That(secondDuplicate.IsSuccess, Is.True);
        var activeForEmail = await database.Context.WorkspaceInvitations
            .Where(i => i.WorkspaceId == seeded.Workspace.Id && i.Email == invalidTarget.Email && i.RevokedAt == null && i.AcceptedAt == null)
            .CountAsync();
        Assert.That(activeForEmail, Is.EqualTo(1));
    }

    [Test]
    public async Task Invitation_ValidatesPermissionsRoleEmailAndExistingMember()
    {
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, plan: WorkspacePlan.Free);
        var member = await TestData.AddUserAsync(database, "member@test.local", "Member");
        await TestData.AddWorkspaceMemberAsync(database, seeded, member);
        var service = CreateInvitationService(database);

        var nonAdmin = await service.CreateAsync(
            member.Id,
            seeded.Workspace.Id,
            new CreateWorkspaceInvitationRequest { Email = "new@test.local" });
        var ownerAssignment = await service.CreateAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            new CreateWorkspaceInvitationRequest { Email = "new@test.local", Role = WorkspaceRole.Owner });
        var invalidEmail = await service.CreateAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            new CreateWorkspaceInvitationRequest { Email = "not-an-email" });
        var existingMember = await service.CreateAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            new CreateWorkspaceInvitationRequest { Email = seeded.Facilitator.Email });
        var invalidRole = await service.CreateAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            new CreateWorkspaceInvitationRequest { Email = "new@test.local", Role = (WorkspaceRole)0 });
        var invalidScope = await service.CreateAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            new CreateWorkspaceInvitationRequest
            {
                Email = "new@test.local",
                Role = WorkspaceRole.Admin,
                TeamAccessScope = (TeamAccessScope)0
            });
        var defaults = new CreateWorkspaceInvitationRequest { Email = "new@test.local" };
        var freeInvite = await service.CreateAsync(
            seeded.Facilitator.Id,
            seeded.Workspace.Id,
            new CreateWorkspaceInvitationRequest
            {
                Email = "new@test.local",
                Role = WorkspaceRole.Member,
                TeamAccessScope = TeamAccessScope.AllTeams
            });

        Assert.That(defaults.Role, Is.EqualTo(WorkspaceRole.Member));
        Assert.That(defaults.TeamAccessScope, Is.EqualTo(TeamAccessScope.SelectedTeams));
        Assert.That(invalidRole.IsSuccess, Is.False);
        Assert.That(invalidScope.IsSuccess, Is.False);
        Assert.That(nonAdmin.IsSuccess, Is.False);
        Assert.That(nonAdmin.Error, Is.EqualTo(ResultError.Forbidden));
        Assert.That(ownerAssignment.IsSuccess, Is.False);
        Assert.That(invalidEmail.IsSuccess, Is.False);
        Assert.That(existingMember.IsSuccess, Is.False);
        Assert.That(existingMember.Error, Is.EqualTo(ResultError.Conflict));
        Assert.That(freeInvite.IsSuccess, Is.True, freeInvite.Message);
        Assert.That(freeInvite.Data!.EmailSent, Is.False);
        Assert.That(freeInvite.Data!.InviteLink, Does.Contain("/invite/"));
        Assert.That(database.Context.OutboxMessages.Any(), Is.False);
    }

    [Test]
    public async Task TeamList_RespectsSelectedTeamsAndIncludesFutureTeamsForAllTeams()
    {
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(database, plan: WorkspacePlan.Pro);
        var selectedUser = await TestData.AddUserAsync(database, "selected-team@test.local", "Selected Team");
        var allTeamsUser = await TestData.AddUserAsync(database, "all-teams@test.local", "All Teams");

        await database.Context.WorkspaceMembers.AddAsync(
            new WorkspaceMember(seeded.Workspace.Id, selectedUser.Id, WorkspaceRole.Member, TeamAccessScope.SelectedTeams));
        await database.Context.WorkspaceMembers.AddAsync(
            new WorkspaceMember(seeded.Workspace.Id, allTeamsUser.Id, WorkspaceRole.Member, TeamAccessScope.AllTeams));
        await database.Context.TeamMembers.AddAsync(new TeamMember(seeded.Team.Id, selectedUser.Id));
        await database.Context.SaveChangesAsync();
        var futureTeam = new Team(seeded.Workspace.Id, "Future Team");
        await database.Context.Teams.AddAsync(futureTeam);
        await database.Context.SaveChangesAsync();
        var teamService = CreateTeamService(database);

        var selectedTeams = await teamService.ListTeamsAsync(selectedUser.Id);
        var allTeams = await teamService.ListTeamsAsync(allTeamsUser.Id);

        Assert.That(selectedTeams.IsSuccess, Is.True);
        Assert.That(selectedTeams.Data!.Select(team => team.Id), Is.EquivalentTo(new[] { seeded.Team.Id }));
        Assert.That(allTeams.IsSuccess, Is.True);
        Assert.That(
            allTeams.Data!.Select(team => team.Id),
            Is.EquivalentTo(new[] { seeded.Team.Id, futureTeam.Id }));

        var denied = await teamService.GetTeamAsync(selectedUser.Id, futureTeam.Id);
        var allowed = await teamService.GetTeamAsync(selectedUser.Id, seeded.Team.Id);
        Assert.That(denied.IsSuccess, Is.False);
        Assert.That(denied.Error, Is.EqualTo(ResultError.NotFound));
        Assert.That(allowed.IsSuccess, Is.True);
    }

    [Test]
    public async Task RetrospectiveAccessPolicy_DeniesUnassignedTeamAndAllowsSharedSummaryTeam()
    {
        using var database = new TestDatabase();
        var seeded = await TestData.CreateRetroAsync(
            database,
            status: Retro.Domain.Retrospectives.Enums.RetrospectiveStatus.Completed,
            plan: WorkspacePlan.Pro);
        var otherTeam = new Team(seeded.Workspace.Id, "Other Team");
        await database.Context.Teams.AddAsync(otherTeam);
        var member = await TestData.AddUserAsync(database, "reviewer@test.local", "Reviewer");
        await database.Context.WorkspaceMembers.AddAsync(
            new WorkspaceMember(seeded.Workspace.Id, member.Id, WorkspaceRole.Member, TeamAccessScope.SelectedTeams));
        await database.Context.TeamMembers.AddAsync(new TeamMember(otherTeam.Id, member.Id));
        await database.Context.SaveChangesAsync();
        var policy = new Retro.Application.Retrospectives.Services.RetrospectiveAccessPolicy(database.Context);
        var caller = new CallerContext(member.Id, null, null);

        var beforeShare = await policy.GetAccessibleAsync(caller, seeded.Retrospective.Id);
        Assert.That(beforeShare.IsSuccess, Is.False);

        await database.Context.SummaryShares.AddAsync(
            new Retro.Domain.Summaries.Entities.SummaryShare(
                seeded.Retrospective.Id,
                otherTeam.Id,
                seeded.Facilitator.Id));
        await database.Context.SaveChangesAsync();

        var boardAfterShare = await policy.GetAccessibleAsync(caller, seeded.Retrospective.Id);
        var summaryAfterShare = await policy.GetSummaryAccessibleAsync(caller, seeded.Retrospective.Id);
        Assert.That(boardAfterShare.IsSuccess, Is.False);
        Assert.That(summaryAfterShare.IsSuccess, Is.True, summaryAfterShare.Message);
    }

    private static WorkspaceInvitationService CreateInvitationService(TestDatabase database)
    {
        var workspaceService = new WorkspaceService(
            database.Context,
            new PlanService(database.Context),
            NullLogger<WorkspaceService>.Instance,
            NoopRetroMetrics.Instance);
        return new WorkspaceInvitationService(
            database.Context,
            workspaceService,
            new PlanService(database.Context),
            new Retro.Application.Outbox.Services.Outbox(database.Context),
            Options.Create(new EmailOptions { PublicBaseUrl = "http://localhost:5152" }),
            NoopRetroMetrics.Instance,
            NullLogger<WorkspaceInvitationService>.Instance);
    }

    private static TeamService CreateTeamService(TestDatabase database)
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
