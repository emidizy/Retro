using System.Net;
using NUnit.Framework;
using Retro.Application.Feedback.Dtos;
using Retro.Application.Retrospectives.Dtos;

namespace Retro.IntegrationTests;

public class GroupingIntegrationTests
{
    [Test]
    public async Task GroupWith_CreatesTabScopedGroupAndSupportsExistingGroupAndUngroup()
    {
        // Arrange
        using var api = new TestApi();
        var facilitator = await api.SignInAsync("grouping-fac@test.local", "Facilitator");
        var workspace = await api.GetFirstWorkspaceAsync(facilitator.Token);
        var team = await api.CreateTeamAsync(facilitator.Token, workspace.Id, "Grouping Team");
        var retrospective = await api.CreateRetrospectiveAsync(facilitator.Token, team.Id, "Grouping Retro");
        var facilitatorJoin = await api.JoinFacilitatorAsync(facilitator.Token, retrospective.Id);
        var detail = await api.SendAsync<RetrospectiveDetailDto>(
            HttpMethod.Get,
            $"/api/retrospectives/{retrospective.Id}",
            null,
            facilitatorJoin.Token);
        var columns = detail.Body!.Data!.Columns;
        var start = await api.SendAsync<RetrospectiveDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/start",
            null,
            facilitatorJoin.Token);
        var source = await api.SendAsync<FeedbackDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/feedback",
            new CreateFeedbackRequest { Content = "Source card", ColumnId = columns[1].Id },
            facilitatorJoin.Token);
        var target = await api.SendAsync<FeedbackDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/feedback",
            new CreateFeedbackRequest { Content = "Target card", ColumnId = columns[0].Id },
            facilitatorJoin.Token);
        var third = await api.SendAsync<FeedbackDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/feedback",
            new CreateFeedbackRequest { Content = "Third card", ColumnId = columns[1].Id },
            facilitatorJoin.Token);
        var discuss = await api.SendAsync<RetrospectiveDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/discuss",
            null,
            facilitatorJoin.Token);

        // Act
        var groupWith = await api.SendAsync<GroupWithFeedbackResponse>(
            HttpMethod.Post,
            $"/api/feedback/{source.Body!.Data!.Id}/group-with",
            new GroupWithFeedbackRequest { TargetFeedbackId = target.Body!.Data!.Id },
            facilitatorJoin.Token);
        var addToGroup = await api.SendAsync<GroupWithFeedbackResponse>(
            HttpMethod.Post,
            $"/api/feedback/{third.Body!.Data!.Id}/group-with",
            new GroupWithFeedbackRequest { TargetFeedbackId = target.Body.Data.Id },
            facilitatorJoin.Token);
        var board = await api.SendAsync<RetrospectiveDetailDto>(
            HttpMethod.Get,
            $"/api/retrospectives/{retrospective.Id}",
            null,
            facilitatorJoin.Token);
        var moveToTab = await api.SendAsync<FeedbackDto>(
            HttpMethod.Post,
            $"/api/feedback/{third.Body.Data.Id}/move",
            new MoveFeedbackRequest { ColumnId = columns[1].Id },
            facilitatorJoin.Token);

        // Assert
        Assert.That(start.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(discuss.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(groupWith.Status, Is.EqualTo(HttpStatusCode.OK));
        var group = groupWith.Body!.Data!;
        Assert.That(group.Group.ColumnId, Is.EqualTo(columns[0].Id));
        Assert.That(group.MovedFeedbackIds, Is.EquivalentTo(new[] { source.Body.Data.Id, target.Body.Data.Id }));
        Assert.That(addToGroup.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(addToGroup.Body!.Data!.Group.Id, Is.EqualTo(group.Group.Id));
        Assert.That(addToGroup.Body.Data.Group.FeedbackCount, Is.EqualTo(3));
        Assert.That(addToGroup.Body.Data.MovedFeedbackIds, Is.EqualTo(new[] { third.Body.Data.Id }));

        var boardData = board.Body!.Data!;
        Assert.That(boardData.Groups, Has.Count.EqualTo(1));
        Assert.That(boardData.Groups[0].ColumnId, Is.EqualTo(columns[0].Id));
        Assert.That(boardData.Feedback.Single(f => f.Id == source.Body.Data.Id).ColumnId, Is.EqualTo(columns[0].Id));
        Assert.That(boardData.Feedback.Single(f => f.Id == source.Body.Data.Id).GroupId, Is.EqualTo(group.Group.Id));
        Assert.That(boardData.Feedback.Single(f => f.Id == target.Body.Data.Id).GroupId, Is.EqualTo(group.Group.Id));
        Assert.That(boardData.Feedback.Single(f => f.Id == third.Body.Data.Id).GroupId, Is.EqualTo(group.Group.Id));

        Assert.That(moveToTab.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(moveToTab.Body!.Data!.ColumnId, Is.EqualTo(columns[1].Id));
        Assert.That(moveToTab.Body.Data.GroupId, Is.Null);
    }
}
