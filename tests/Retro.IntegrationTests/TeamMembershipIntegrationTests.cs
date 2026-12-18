using System.Net;
using NUnit.Framework;
using Retro.Application.Retrospectives.Dtos;
using Retro.Application.Summaries.Dtos;
using Retro.Application.Teams.Dtos;
using Retro.Application.Workspaces.Dtos;
using Retro.Domain.Workspaces.Enums;

namespace Retro.IntegrationTests;

public class TeamMembershipIntegrationTests
{
    [Test]
    public async Task TeamAssignment_RestrictsTeamListAndSummarySharingAllowsSelectedTeam()
    {
        using var api = new TestApi();
        var owner = await api.SignInAsync("owner-membership@test.local", "Owner");
        var workspace = await api.GetFirstWorkspaceAsync(owner.Token);
        var planResponse = await api.SendAsync<WorkspaceDto>(
            HttpMethod.Put,
            $"/api/workspaces/{workspace.Id}/plan",
            new UpdateWorkspacePlanRequest { Plan = WorkspacePlan.Pro },
            owner.Token);
        Assert.That(planResponse.Status, Is.EqualTo(HttpStatusCode.OK), planResponse.Body?.Message);

        var teamA = await api.CreateTeamAsync(owner.Token, workspace.Id, "Team A");
        var teamB = await api.CreateTeamAsync(owner.Token, workspace.Id, "Team B");
        var member = await api.SignInAsync("team-member@test.local", "Team Member");

        var inviteResponse = await api.SendAsync<WorkspaceInvitationDto>(
            HttpMethod.Post,
            $"/api/workspaces/{workspace.Id}/invitations",
            new CreateWorkspaceInvitationRequest
            {
                Email = "team-member@test.local",
                Role = WorkspaceRole.Member,
                TeamAccessScope = TeamAccessScope.SelectedTeams,
                TeamIds = [teamB.Id]
            },
            owner.Token);
        Assert.That(inviteResponse.Status, Is.EqualTo(HttpStatusCode.Created), inviteResponse.Body?.Message);
        Assert.That(inviteResponse.Body!.Data!.TeamIds, Is.EqualTo(new[] { teamB.Id }));
        Assert.That(inviteResponse.Body!.Data!.EmailSent, Is.True);
        var inviteToken = inviteResponse.Body!.Data!.InviteLink!.Split("/invite/")[1];

        var acceptResponse = await api.SendAsync<AcceptWorkspaceInvitationResponse>(
            HttpMethod.Post,
            $"/api/workspace-invitations/{inviteToken}/accept",
            null,
            member.Token);
        Assert.That(acceptResponse.Status, Is.EqualTo(HttpStatusCode.OK), acceptResponse.Body?.Message);

        var memberTeams = await api.SendAsync<List<TeamDto>>(HttpMethod.Get, "/api/teams", null, member.Token);
        Assert.That(memberTeams.Status, Is.EqualTo(HttpStatusCode.OK), memberTeams.Body?.Message);
        Assert.That(memberTeams.Body!.Data!.Select(team => team.Id), Is.EquivalentTo(new[] { teamB.Id }));

        var hiddenTeam = await api.SendAsync<TeamDto>(HttpMethod.Get, $"/api/teams/{teamA.Id}", null, member.Token);
        Assert.That(hiddenTeam.Status, Is.EqualTo(HttpStatusCode.NotFound));

        var retrospective = await api.CreateRetrospectiveAsync(owner.Token, teamA.Id, "Shared summary");
        var start = await api.SendAsync<RetrospectiveDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/start",
            null,
            owner.Token);
        Assert.That(start.Status, Is.EqualTo(HttpStatusCode.OK), start.Body?.Message);
        var discuss = await api.SendAsync<RetrospectiveDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/discuss",
            null,
            owner.Token);
        Assert.That(discuss.Status, Is.EqualTo(HttpStatusCode.OK), discuss.Body?.Message);
        var complete = await api.SendAsync<RetrospectiveDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/complete",
            null,
            owner.Token);
        Assert.That(complete.Status, Is.EqualTo(HttpStatusCode.OK), complete.Body?.Message);

        var beforeShare = await api.SendAsync<RetrospectiveSummaryDto>(
            HttpMethod.Get,
            $"/api/retrospectives/{retrospective.Id}/summary",
            null,
            member.Token);
        Assert.That(beforeShare.Status, Is.EqualTo(HttpStatusCode.Forbidden));

        var share = await api.SendAsync<SummaryShareOptionsResponse>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/summary/share",
            new ShareSummaryRequest { TeamIds = [teamB.Id] },
            owner.Token);
        Assert.That(share.Status, Is.EqualTo(HttpStatusCode.OK), share.Body?.Message);
        Assert.That(share.Body!.Data!.Teams.Single(team => team.Id == teamB.Id).IsShared, Is.True);

        var afterShare = await api.SendAsync<RetrospectiveSummaryDto>(
            HttpMethod.Get,
            $"/api/retrospectives/{retrospective.Id}/summary",
            null,
            member.Token);
        Assert.That(afterShare.Status, Is.EqualTo(HttpStatusCode.OK), afterShare.Body?.Message);
    }
}
