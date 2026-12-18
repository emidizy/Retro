using System.Net;
using NUnit.Framework;
using Retro.Application.Feedback.Dtos;
using Retro.Application.Retrospectives.Dtos;

namespace Retro.IntegrationTests;

public class DraftsIntegrationTests
{
    [Test]
    public async Task PrivateDrafts_AreAuthorOnlyAndPublishIntoSharedFeedback()
    {
        // Arrange
        using var api = new TestApi();
        var facilitator = await api.SignInAsync("drafts-fac@test.local", "Facilitator");
        var workspace = await api.GetFirstWorkspaceAsync(facilitator.Token);
        var team = await api.CreateTeamAsync(facilitator.Token, workspace.Id, "Drafts Team");
        var retrospective = await api.CreateRetrospectiveAsync(facilitator.Token, team.Id, "Drafts Retro");
        var facilitatorJoin = await api.JoinFacilitatorAsync(facilitator.Token, retrospective.Id);
        var detail = await api.SendAsync<RetrospectiveDetailDto>(
            HttpMethod.Get,
            $"/api/retrospectives/{retrospective.Id}",
            null,
            facilitatorJoin.Token);
        var columnId = detail.Body!.Data!.Columns[0].Id;
        var start = await api.SendAsync<RetrospectiveDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/start",
            null,
            facilitatorJoin.Token);
        Assert.That(start.Status, Is.EqualTo(HttpStatusCode.OK));
        var invitation = await api.SendAsync<InvitationResponse>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/invitation",
            null,
            facilitatorJoin.Token);
        var guestJoin = await api.SendAsync<JoinRetrospectiveResponse>(
            HttpMethod.Post,
            $"/api/invitations/{invitation.Body!.Data!.Token}/join",
            new JoinRetrospectiveRequest { IsAnonymous = false },
            null);
        var guest = guestJoin.Body!.Data!;

        // Act
        var guestCreate = await api.SendAsync<FeedbackDraftDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/drafts",
            new CreateDraftRequest { Content = "Private idea", ColumnId = columnId },
            guest.Token);
        var draft = guestCreate.Body!.Data!;
        var guestDrafts = await api.SendAsync<List<FeedbackDraftDto>>(
            HttpMethod.Get,
            $"/api/retrospectives/{retrospective.Id}/drafts",
            null,
            guest.Token);
        var facilitatorDrafts = await api.SendAsync<List<FeedbackDraftDto>>(
            HttpMethod.Get,
            $"/api/retrospectives/{retrospective.Id}/drafts",
            null,
            facilitatorJoin.Token);
        var facilitatorEdit = await api.SendAsync<FeedbackDraftDto>(
            HttpMethod.Put,
            $"/api/drafts/{draft.Id}",
            new UpdateDraftRequest { Content = "Facilitator edit", ColumnId = columnId },
            facilitatorJoin.Token);
        var facilitatorPublish = await api.SendAsync<FeedbackDto>(
            HttpMethod.Post,
            $"/api/drafts/{draft.Id}/publish",
            null,
            facilitatorJoin.Token);
        var guestSecondDraft = await api.SendAsync<FeedbackDraftDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/drafts",
            new CreateDraftRequest { Content = "Second private idea", ColumnId = columnId },
            guest.Token);
        var publish = await api.SendAsync<FeedbackDto>(
            HttpMethod.Post,
            $"/api/drafts/{draft.Id}/publish",
            null,
            guest.Token);
        var guestDraftsAfterPublish = await api.SendAsync<List<FeedbackDraftDto>>(
            HttpMethod.Get,
            $"/api/retrospectives/{retrospective.Id}/drafts",
            null,
            guest.Token);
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
        var completedRead = await api.SendAsync<List<FeedbackDraftDto>>(
            HttpMethod.Get,
            $"/api/retrospectives/{retrospective.Id}/drafts",
            null,
            guest.Token);
        var completedCreate = await api.SendAsync<FeedbackDraftDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/drafts",
            new CreateDraftRequest { Content = "Late", ColumnId = columnId },
            guest.Token);
        var completedPublish = await api.SendAsync<FeedbackDto>(
            HttpMethod.Post,
            $"/api/drafts/{guestSecondDraft.Body!.Data!.Id}/publish",
            null,
            guest.Token);

        // Assert
        Assert.That(guestCreate.Status, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(guestDrafts.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(guestDrafts.Body!.Data!.Select(d => d.Id), Is.EqualTo(new[] { draft.Id }));
        Assert.That(facilitatorDrafts.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(facilitatorDrafts.Body!.Data!, Is.Empty);
        Assert.That(facilitatorEdit.Status, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(facilitatorPublish.Status, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(publish.Status, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(publish.Body!.Data!.Content, Is.EqualTo("Private idea"));
        Assert.That(publish.Body.Data.ColumnId, Is.EqualTo(columnId));
        Assert.That(guestDraftsAfterPublish.Body!.Data!.Select(d => d.Id), Is.EqualTo(new[] { guestSecondDraft.Body!.Data!.Id }));
        Assert.That(discuss.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(complete.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(completedRead.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(completedRead.Body!.Data!.Select(d => d.Content), Is.EqualTo(new[] { "Second private idea" }));
        Assert.That(completedCreate.Status, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(completedPublish.Status, Is.EqualTo(HttpStatusCode.Conflict));
    }

    [Test]
    public async Task PublishAllDrafts_PublishesOnlyTheCallersDrafts()
    {
        // Arrange
        using var api = new TestApi();
        var facilitator = await api.SignInAsync("drafts-all-fac@test.local", "Facilitator");
        var workspace = await api.GetFirstWorkspaceAsync(facilitator.Token);
        var team = await api.CreateTeamAsync(facilitator.Token, workspace.Id, "Drafts All Team");
        var retrospective = await api.CreateRetrospectiveAsync(facilitator.Token, team.Id, "Drafts All Retro");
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
        var invitation = await api.SendAsync<InvitationResponse>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/invitation",
            null,
            facilitatorJoin.Token);
        var guestJoin = await api.SendAsync<JoinRetrospectiveResponse>(
            HttpMethod.Post,
            $"/api/invitations/{invitation.Body!.Data!.Token}/join",
            new JoinRetrospectiveRequest { IsAnonymous = false },
            null);
        var guest = guestJoin.Body!.Data!;
        var guestFirst = await api.SendAsync<FeedbackDraftDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/drafts",
            new CreateDraftRequest { Content = "Guest first", ColumnId = columns[0].Id },
            guest.Token);
        var guestSecond = await api.SendAsync<FeedbackDraftDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/drafts",
            new CreateDraftRequest { Content = "Guest second", ColumnId = columns[1].Id },
            guest.Token);
        var facilitatorDraft = await api.SendAsync<FeedbackDraftDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/drafts",
            new CreateDraftRequest { Content = "Facilitator private", ColumnId = columns[0].Id },
            facilitatorJoin.Token);

        // Act
        var publishAll = await api.SendAsync<List<FeedbackDto>>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/drafts/publish-all",
            null,
            guest.Token);
        var guestDrafts = await api.SendAsync<List<FeedbackDraftDto>>(
            HttpMethod.Get,
            $"/api/retrospectives/{retrospective.Id}/drafts",
            null,
            guest.Token);
        var facilitatorDrafts = await api.SendAsync<List<FeedbackDraftDto>>(
            HttpMethod.Get,
            $"/api/retrospectives/{retrospective.Id}/drafts",
            null,
            facilitatorJoin.Token);
        var sharedFeedback = await api.SendAsync<List<FeedbackDto>>(
            HttpMethod.Get,
            $"/api/retrospectives/{retrospective.Id}/feedback",
            null,
            facilitatorJoin.Token);

        // Assert
        Assert.That(guestFirst.Status, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(guestSecond.Status, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(facilitatorDraft.Status, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(publishAll.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(publishAll.Body!.Data!.Select(f => f.Content), Is.EqualTo(new[] { "Guest first", "Guest second" }));
        Assert.That(guestDrafts.Body!.Data!, Is.Empty);
        Assert.That(facilitatorDrafts.Body!.Data!.Select(d => d.Id), Is.EqualTo(new[] { facilitatorDraft.Body!.Data!.Id }));
        Assert.That(sharedFeedback.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(sharedFeedback.Body!.Data!.Select(f => f.Content), Is.EqualTo(new[] { "Guest first", "Guest second" }));
    }
}
