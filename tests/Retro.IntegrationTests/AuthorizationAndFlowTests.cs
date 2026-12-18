using System.Net;
using NUnit.Framework;
using Retro.Application.ActionItems.Dtos;
using Retro.Application.Engagement.Dtos;
using Retro.Application.Feedback.Dtos;
using Retro.Application.Identity.Dtos;
using Retro.Application.Retrospectives.Dtos;
using Retro.Application.Summaries.Dtos;
using Retro.Application.Teams.Dtos;
using Retro.Application.Workspaces.Dtos;
using Retro.Domain.Engagement.Enums;
using Retro.Domain.Retrospectives.Enums;
using Retro.Domain.Workspaces.Enums;

namespace Retro.IntegrationTests;

public class AuthorizationAndFlowTests
{
    [Test]
    public async Task WorkspaceData_IsIsolatedBetweenUsers()
    {
        // Arrange
        using var api = new TestApi();
        var ownerAuth = await api.SignInAsync("owner@test.local", "Owner");
        var otherAuth = await api.SignInAsync("other@test.local", "Other");
        var workspace = await api.GetFirstWorkspaceAsync(ownerAuth.Token);
        var team = await api.CreateTeamAsync(ownerAuth.Token, workspace.Id, "Owner Team");
        var retrospective = await api.CreateRetrospectiveAsync(ownerAuth.Token, team.Id, "Private Retro");

        // Act
        var getRetro = await api.SendAsync<RetrospectiveDetailDto>(
            HttpMethod.Get,
            $"/api/retrospectives/{retrospective.Id}",
            null,
            otherAuth.Token);
        var getTeam = await api.SendAsync<TeamDto>(HttpMethod.Get, $"/api/teams/{team.Id}", null, otherAuth.Token);
        var createTeam = await api.SendAsync<TeamDto>(
            HttpMethod.Post,
            "/api/teams",
            new CreateTeamRequest { WorkspaceId = workspace.Id, Name = "Intruder Team" },
            otherAuth.Token);

        // Assert
        Assert.That(getRetro.Status, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(getTeam.Status, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(createTeam.Status, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task AuthenticationConfig_IsExposed()
    {
        // Arrange
        using var api = new TestApi();

        // Act
        var response = await api.SendAsync<AuthConfigResponse>(HttpMethod.Get, "/api/auth/config", null, null);

        // Assert
        Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Body!.Data!.DevLoginEnabled, Is.True);
    }

    [Test]
    public async Task MetricsEndpoint_ExposesUsageMetrics()
    {
        // Arrange
        using var api = new TestApi();
        var signIn = await api.SendAsync<AuthResponse>(
            HttpMethod.Post,
            "/api/auth/dev",
            new DevSignInRequest { Email = "metrics@test.local", DisplayName = "Metrics User" },
            null);

        // Act
        var metrics = await api.SendRawAsync(HttpMethod.Get, "/metrics", null);

        // Assert
        Assert.That(signIn.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(metrics.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(metrics.Content, Does.Contain("retro_auth_signins_total"));
        Assert.That(metrics.Content, Does.Contain("retro_http_requests_total"));
    }

    [Test]
    public async Task FullRetrospectiveFlow_WorksAndEnforcesStageRules()
    {
        // Arrange
        using var api = new TestApi();
        var facilitator = await api.SignInAsync("facilitator@test.local", "Facilitator");
        var workspace = await api.GetFirstWorkspaceAsync(facilitator.Token);
        var team = await api.CreateTeamAsync(facilitator.Token, workspace.Id, "Product Team");
        var created = await api.CreateRetrospectiveAsync(facilitator.Token, team.Id, "Sprint 1 Retro");
        var facilitatorJoin = await api.JoinFacilitatorAsync(facilitator.Token, created.Id);
        var detail = await api.SendAsync<RetrospectiveDetailDto>(
            HttpMethod.Get,
            $"/api/retrospectives/{created.Id}",
            null,
            facilitatorJoin.Token);
        var columnId = detail.Body!.Data!.Columns[0].Id;

        // Act
        var start = await api.SendAsync<RetrospectiveDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{created.Id}/start",
            null,
            facilitatorJoin.Token);
        var invitation = await api.SendAsync<InvitationResponse>(
            HttpMethod.Post,
            $"/api/retrospectives/{created.Id}/invitation",
            null,
            facilitatorJoin.Token);
        var guestJoin = await api.SendAsync<JoinRetrospectiveResponse>(
            HttpMethod.Post,
            $"/api/invitations/{invitation.Body!.Data!.Token}/join",
            new JoinRetrospectiveRequest { IsAnonymous = true },
            null);
        var guest = guestJoin.Body!.Data!;
        var feedback = await api.SendAsync<FeedbackDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{created.Id}/feedback",
            new CreateFeedbackRequest { Content = "Pairing helped the team", ColumnId = columnId, IsAnonymous = true },
            guest.Token);
        var feedbackData = feedback.Body!.Data!;
        var discuss = await api.SendAsync<RetrospectiveDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{created.Id}/discuss",
            null,
            facilitatorJoin.Token);
        var group = await api.SendAsync<FeedbackGroupDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{created.Id}/groups",
            new CreateFeedbackGroupRequest { ColumnId = columnId, Title = "Process" },
            facilitatorJoin.Token);
        var groupData = group.Body!.Data!;
        var move = await api.SendAsync<FeedbackDto>(
            HttpMethod.Post,
            $"/api/feedback/{feedbackData.Id}/move",
            new MoveFeedbackRequest { GroupId = groupData.Id },
            facilitatorJoin.Token);
        var reaction = await api.SendAsync<ReactionSummaryDto>(
            HttpMethod.Post,
            $"/api/feedback/{feedbackData.Id}/reactions",
            new AddReactionRequest { ReactionType = ReactionType.ThumbsUp },
            guest.Token);
        var vote = await api.SendAsync<int>(
            HttpMethod.Post,
            $"/api/feedback/{feedbackData.Id}/votes",
            null,
            guest.Token);
        var duplicateVote = await api.SendAsync<int>(
            HttpMethod.Post,
            $"/api/feedback/{feedbackData.Id}/votes",
            null,
            guest.Token);
        var action = await api.SendAsync<ActionItemDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{created.Id}/actions",
            new CreateActionItemRequest
            {
                Description = "Keep pairing sessions",
                FeedbackItemId = feedbackData.Id,
                AssignedToParticipantId = guest.ParticipantId,
                DueDate = new DateOnly(2027, 2, 1)
            },
            facilitatorJoin.Token);
        var complete = await api.SendAsync<RetrospectiveDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{created.Id}/complete",
            null,
            facilitatorJoin.Token);
        var lateFeedback = await api.SendAsync<FeedbackDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{created.Id}/feedback",
            new CreateFeedbackRequest { Content = "Too late", ColumnId = columnId },
            guest.Token);
        var summary = await api.SendAsync<RetrospectiveSummaryDto>(
            HttpMethod.Get,
            $"/api/retrospectives/{created.Id}/summary",
            null,
            facilitatorJoin.Token);
        var markdown = await api.SendRawAsync(
            HttpMethod.Get,
            $"/api/retrospectives/{created.Id}/export/markdown",
            facilitatorJoin.Token);
        var csvOnFreePlan = await api.SendRawAsync(
            HttpMethod.Get,
            $"/api/retrospectives/{created.Id}/export/csv",
            facilitatorJoin.Token);
        var upgrade = await api.SendAsync<WorkspaceDto>(
            HttpMethod.Put,
            $"/api/workspaces/{workspace.Id}/plan",
            new UpdateWorkspacePlanRequest { Plan = WorkspacePlan.Pro },
            facilitator.Token);
        var csv = await api.SendRawAsync(
            HttpMethod.Get,
            $"/api/retrospectives/{created.Id}/export/csv",
            facilitatorJoin.Token);

        // Assert
        Assert.That(facilitatorJoin.IsFacilitator, Is.True);
        Assert.That(start.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(start.Body!.Data!.Status, Is.EqualTo(RetrospectiveStatus.Collecting));
        Assert.That(invitation.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(guestJoin.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(guest.IsAnonymous, Is.True);
        Assert.That(feedback.Status, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(feedbackData.AuthorDisplayName, Is.EqualTo("Anonymous"));
        Assert.That(discuss.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(group.Status, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(groupData.ColumnId, Is.EqualTo(columnId));
        Assert.That(move.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(move.Body!.Data!.GroupId, Is.EqualTo(groupData.Id));
        Assert.That(reaction.Status, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(vote.Status, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(vote.Body!.Data, Is.EqualTo(1));
        Assert.That(duplicateVote.Status, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(action.Status, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(action.Body!.Data!.AssignedToDisplayName, Is.EqualTo("Anonymous"));
        Assert.That(complete.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(complete.Body!.Data!.Status, Is.EqualTo(RetrospectiveStatus.Completed));
        Assert.That(lateFeedback.Status, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(summary.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(
            summary.Body!.Data!.Categories.Single(c => c.ColumnId == columnId).Items,
            Has.Count.EqualTo(1));
        Assert.That(summary.Body.Data.Statistics.TotalVotes, Is.EqualTo(1));
        Assert.That(summary.Body.Data.ActionItems, Has.Count.EqualTo(1));
        Assert.That(markdown.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(markdown.Content, Does.Contain("Sprint 1 Retro"));
        Assert.That(markdown.Content, Does.Contain("Pairing helped the team"));
        Assert.That(csvOnFreePlan.Status, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(upgrade.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(csv.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(csv.Content, Does.Contain("RecordType,Id,Content"));
        Assert.That(csv.Content, Does.Contain("Keep pairing sessions"));
    }

    [Test]
    public async Task FreePlan_LimitsTeamsAndTemplates()
    {
        // Arrange
        using var api = new TestApi();
        var user = await api.SignInAsync("free@test.local", "Free User");
        var workspace = await api.GetFirstWorkspaceAsync(user.Token);
        await api.CreateTeamAsync(user.Token, workspace.Id, "First Team");
        var teams = await api.SendAsync<List<TeamDto>>(HttpMethod.Get, "/api/teams", null, user.Token);

        // Act
        var secondTeam = await api.SendAsync<TeamDto>(
            HttpMethod.Post,
            "/api/teams",
            new CreateTeamRequest { WorkspaceId = workspace.Id, Name = "Second Team" },
            user.Token);
        var proTemplate = await api.SendAsync<RetrospectiveDto>(
            HttpMethod.Post,
            $"/api/teams/{teams.Body!.Data![0].Id}/retrospectives",
            new CreateRetrospectiveRequest { Title = "Pro template", TemplateType = RetrospectiveTemplate.FourLs },
            user.Token);

        // Assert
        Assert.That(secondTeam.Status, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(proTemplate.Status, Is.EqualTo(HttpStatusCode.Forbidden));
    }
}
