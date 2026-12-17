using System.Net;
using NUnit.Framework;
using Retro.Application.Feedback.Dtos;
using Retro.Application.Retrospectives.Dtos;
using Retro.Application.Summaries.Dtos;

namespace Retro.IntegrationTests;

public class PrivateFeedbackIntegrationTests
{
    [Test]
    public async Task PrivateFeedback_StaysOnBoardButIsExcludedFromSummary()
    {
        // Arrange
        using var api = new TestApi();
        var facilitator = await api.SignInAsync("private-feedback-fac@test.local", "Facilitator");
        var workspace = await api.GetFirstWorkspaceAsync(facilitator.Token);
        var team = await api.CreateTeamAsync(facilitator.Token, workspace.Id, "Private Feedback Team");
        var retrospective = await api.CreateRetrospectiveAsync(facilitator.Token, team.Id, "Private Feedback Retro");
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
        Assert.That(start.Status, Is.EqualTo(HttpStatusCode.OK));

        // Act
        var publicFeedback = await api.SendAsync<FeedbackDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/feedback",
            new CreateFeedbackRequest { Content = "Share with summary", ColumnId = columns[0].Id },
            facilitatorJoin.Token);
        var privateFeedback = await api.SendAsync<FeedbackDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/feedback",
            new CreateFeedbackRequest { Content = "Keep out of summary", ColumnId = columns[1].Id, IsPrivate = true },
            facilitatorJoin.Token);
        var toggledFeedback = await api.SendAsync<FeedbackDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/feedback",
            new CreateFeedbackRequest { Content = "Hide after posting", ColumnId = columns[2].Id },
            facilitatorJoin.Token);
        var privacy = await api.SendAsync<FeedbackDto>(
            HttpMethod.Put,
            $"/api/feedback/{toggledFeedback.Body!.Data!.Id}/privacy",
            new SetFeedbackPrivacyRequest { IsPrivate = true },
            facilitatorJoin.Token);
        var discuss = await api.SendAsync<RetrospectiveDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/discuss",
            null,
            facilitatorJoin.Token);
        var complete = await api.SendAsync<RetrospectiveDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/complete",
            null,
            facilitatorJoin.Token);
        var board = await api.SendAsync<RetrospectiveDetailDto>(
            HttpMethod.Get,
            $"/api/retrospectives/{retrospective.Id}",
            null,
            facilitatorJoin.Token);
        var summary = await api.SendAsync<RetrospectiveSummaryDto>(
            HttpMethod.Get,
            $"/api/retrospectives/{retrospective.Id}/summary",
            null,
            facilitatorJoin.Token);

        // Assert
        Assert.That(publicFeedback.Status, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(privateFeedback.Status, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(privateFeedback.Body!.Data!.IsPrivate, Is.True);
        Assert.That(toggledFeedback.Status, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(toggledFeedback.Body!.Data!.IsPrivate, Is.False);
        Assert.That(privacy.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(privacy.Body!.Data!.IsPrivate, Is.True);
        Assert.That(discuss.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(complete.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(board.Body!.Data!.Feedback, Has.Count.EqualTo(3));
        Assert.That(
            board.Body.Data!.Feedback!.Where(f => f.IsPrivate).Select(f => f.Content),
            Is.EquivalentTo(new[] { "Keep out of summary", "Hide after posting" }));
        Assert.That(summary.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(
            summary.Body!.Data!.Categories.SelectMany(c => c.Items).Select(i => i.Content),
            Is.EqualTo(new[] { "Share with summary" }));
        Assert.That(summary.Body.Data.Statistics.TotalFeedbackItems, Is.EqualTo(1));
    }
}
