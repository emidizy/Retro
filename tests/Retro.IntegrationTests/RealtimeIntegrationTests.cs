using System.Net;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Retro.Application.Feedback.Dtos;
using Retro.Application.Identity.Dtos;
using Retro.Application.Retrospectives.Dtos;
using Retro.Application.Workspaces.Dtos;
using Retro.Domain.Retrospectives.Enums;
using Retro.Domain.Workspaces.Enums;

namespace Retro.IntegrationTests;

public class RealtimeIntegrationTests
{
    [Test]
    public async Task FeedbackCreated_IsDeliveredToConnectedParticipants()
    {
        // Arrange
        using var api = new TestApi();
        var facilitator = await api.SignInAsync("realtime-fac@test.local", "Facilitator");
        var workspace = await api.GetFirstWorkspaceAsync(facilitator.Token);
        var team = await api.CreateTeamAsync(facilitator.Token, workspace.Id, "Realtime Team");
        var active = await CreateActiveRetroAsync(api, facilitator, team.Id, "Realtime Retro");
        await using var facilitatorConnection = await ConnectAsync(api, active.FacilitatorToken, active.RetrospectiveId);
        await using var guestConnection = await ConnectAsync(api, active.GuestToken, active.RetrospectiveId);
        var facilitatorReceived = new TaskCompletionSource<FeedbackDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        var guestReceived = new TaskCompletionSource<FeedbackDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        facilitatorConnection.On<FeedbackDto>("FeedbackCreated", dto => facilitatorReceived.TrySetResult(dto));
        guestConnection.On<FeedbackDto>("FeedbackCreated", dto => guestReceived.TrySetResult(dto));

        // Act
        var created = await api.SendAsync<FeedbackDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{active.RetrospectiveId}/feedback",
            new CreateFeedbackRequest { Content = "Live note", ColumnId = active.ColumnId, IsAnonymous = true },
            active.GuestToken);
        var facilitatorEvent = await facilitatorReceived.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var guestEvent = await guestReceived.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // Assert
        Assert.That(created.Status, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(facilitatorEvent.Content, Is.EqualTo("Live note"));
        Assert.That(facilitatorEvent.AuthorDisplayName, Is.EqualTo("Anonymous"));
        Assert.That(guestEvent.Content, Is.EqualTo("Live note"));
    }

    [Test]
    public async Task ColumnCreated_IsDeliveredToConnectedParticipants()
    {
        // Arrange
        using var api = new TestApi();
        var facilitator = await api.SignInAsync("realtime-col-fac@test.local", "Facilitator");
        var workspace = await api.GetFirstWorkspaceAsync(facilitator.Token);
        var team = await api.CreateTeamAsync(facilitator.Token, workspace.Id, "Column Realtime Team");
        var upgrade = await api.SendAsync<WorkspaceDto>(
            HttpMethod.Put,
            $"/api/workspaces/{workspace.Id}/plan",
            new UpdateWorkspacePlanRequest { Plan = WorkspacePlan.Pro },
            facilitator.Token);
        Assert.That(upgrade.Status, Is.EqualTo(HttpStatusCode.OK));
        var active = await CreateActiveRetroAsync(api, facilitator, team.Id, "Column Realtime Retro");
        await using var facilitatorConnection = await ConnectAsync(api, active.FacilitatorToken, active.RetrospectiveId);
        await using var guestConnection = await ConnectAsync(api, active.GuestToken, active.RetrospectiveId);
        var facilitatorReceived = new TaskCompletionSource<RetrospectiveColumnDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        var guestReceived = new TaskCompletionSource<RetrospectiveColumnDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        facilitatorConnection.On<RetrospectiveColumnDto>("ColumnCreated", dto => facilitatorReceived.TrySetResult(dto));
        guestConnection.On<RetrospectiveColumnDto>("ColumnCreated", dto => guestReceived.TrySetResult(dto));

        // Act
        var created = await api.SendAsync<RetrospectiveColumnDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{active.RetrospectiveId}/columns",
            new CreateColumnRequest { Title = "Live tab" },
            active.FacilitatorToken);
        var facilitatorEvent = await facilitatorReceived.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var guestEvent = await guestReceived.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // Assert
        Assert.That(created.Status, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(facilitatorEvent.Title, Is.EqualTo("Live tab"));
        Assert.That(guestEvent.Id, Is.EqualTo(facilitatorEvent.Id));
    }

    [Test]
    public async Task Events_DoNotLeakBetweenRetrospectives()
    {
        // Arrange
        using var api = new TestApi();
        var facilitator = await api.SignInAsync("isolation-fac@test.local", "Facilitator");
        var workspace = await api.GetFirstWorkspaceAsync(facilitator.Token);
        var team = await api.CreateTeamAsync(facilitator.Token, workspace.Id, "Isolation Team");
        var first = await CreateActiveRetroAsync(api, facilitator, team.Id, "Retro One");
        var second = await CreateActiveRetroAsync(api, facilitator, team.Id, "Retro Two");
        await using var firstConnection = await ConnectAsync(api, first.GuestToken, first.RetrospectiveId);
        await using var secondConnection = await ConnectAsync(api, second.GuestToken, second.RetrospectiveId);
        var firstReceived = new TaskCompletionSource<FeedbackDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondReceived = new TaskCompletionSource<FeedbackDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        firstConnection.On<FeedbackDto>("FeedbackCreated", dto => firstReceived.TrySetResult(dto));
        secondConnection.On<FeedbackDto>("FeedbackCreated", dto => secondReceived.TrySetResult(dto));

        // Act
        var created = await api.SendAsync<FeedbackDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{first.RetrospectiveId}/feedback",
            new CreateFeedbackRequest { Content = "Only for retro one", ColumnId = first.ColumnId },
            first.GuestToken);
        await firstReceived.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await Task.Delay(500);

        // Assert
        Assert.That(created.Status, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(secondReceived.Task.IsCompleted, Is.False);
    }

    [Test]
    public async Task ReviewStateChanged_IsDeliveredAndOnlyFacilitatorCanChangeIt()
    {
        // Arrange
        using var api = new TestApi();
        var facilitator = await api.SignInAsync("realtime-review-fac@test.local", "Facilitator");
        var workspace = await api.GetFirstWorkspaceAsync(facilitator.Token);
        var team = await api.CreateTeamAsync(facilitator.Token, workspace.Id, "Review Realtime Team");
        var active = await CreateActiveRetroAsync(api, facilitator, team.Id, "Review Realtime Retro");
        var discuss = await api.SendAsync<RetrospectiveDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{active.RetrospectiveId}/discuss",
            null,
            active.FacilitatorToken);
        Assert.That(discuss.Status, Is.EqualTo(HttpStatusCode.OK));
        await using var facilitatorConnection = await ConnectAsync(api, active.FacilitatorToken, active.RetrospectiveId);
        await using var guestConnection = await ConnectAsync(api, active.GuestToken, active.RetrospectiveId);
        var facilitatorReceived = new TaskCompletionSource<RetrospectiveReviewStateDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        var guestReceived = new TaskCompletionSource<RetrospectiveReviewStateDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        facilitatorConnection.On<RetrospectiveReviewStateDto>("ReviewStateChanged", dto => facilitatorReceived.TrySetResult(dto));
        guestConnection.On<RetrospectiveReviewStateDto>("ReviewStateChanged", dto => guestReceived.TrySetResult(dto));

        // Act
        var denied = await api.SendAsync<RetrospectiveReviewStateDto>(
            HttpMethod.Put,
            $"/api/retrospectives/{active.RetrospectiveId}/review-state",
            new UpdateReviewStateRequest { Active = true, Filter = ReviewFilterType.Anonymous },
            active.GuestToken);
        var updated = await api.SendAsync<RetrospectiveReviewStateDto>(
            HttpMethod.Put,
            $"/api/retrospectives/{active.RetrospectiveId}/review-state",
            new UpdateReviewStateRequest
            {
                Active = true,
                Filter = ReviewFilterType.All,
                FocusActive = true,
                FocusEntryKey = "card:realtime-focus"
            },
            active.FacilitatorToken);
        var facilitatorEvent = await facilitatorReceived.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var guestEvent = await guestReceived.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // Assert
        Assert.That(denied.Status, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(updated.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(updated.Body!.Data!.Active, Is.True);
        Assert.That(updated.Body.Data.Filter, Is.EqualTo(ReviewFilterType.All));
        Assert.That(updated.Body.Data.FocusActive, Is.True);
        Assert.That(updated.Body.Data.FocusEntryKey, Is.EqualTo("card:realtime-focus"));
        Assert.That(facilitatorEvent.Active, Is.True);
        Assert.That(guestEvent.Active, Is.True);
        Assert.That(guestEvent.Filter, Is.EqualTo(ReviewFilterType.All));
        Assert.That(guestEvent.FocusActive, Is.True);
        Assert.That(guestEvent.FocusEntryKey, Is.EqualTo("card:realtime-focus"));
    }

    [Test]
    public async Task IceBreakerStateChanged_IsDeliveredAndControlledByFacilitator()
    {
        // Arrange
        using var api = new TestApi();
        var facilitator = await api.SignInAsync("realtime-ice-fac@test.local", "Facilitator");
        var workspace = await api.GetFirstWorkspaceAsync(facilitator.Token);
        var team = await api.CreateTeamAsync(facilitator.Token, workspace.Id, "Ice Breaker Realtime Team");
        var active = await CreateActiveRetroAsync(api, facilitator, team.Id, "Ice Breaker Realtime Retro");
        await using var facilitatorConnection = await ConnectAsync(api, active.FacilitatorToken, active.RetrospectiveId);
        await using var guestConnection = await ConnectAsync(api, active.GuestToken, active.RetrospectiveId);
        var facilitatorReceived = new TaskCompletionSource<RetrospectiveIceBreakerStateDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        var guestReceived = new TaskCompletionSource<RetrospectiveIceBreakerStateDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        facilitatorConnection.On<RetrospectiveIceBreakerStateDto>("IceBreakerStateChanged", dto => facilitatorReceived.TrySetResult(dto));
        guestConnection.On<RetrospectiveIceBreakerStateDto>("IceBreakerStateChanged", dto => guestReceived.TrySetResult(dto));

        // Act
        var deniedStart = await api.SendAsync<RetrospectiveDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{active.RetrospectiveId}/ice-breaker",
            null,
            active.GuestToken);
        var started = await api.SendAsync<RetrospectiveDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{active.RetrospectiveId}/ice-breaker",
            null,
            active.FacilitatorToken);
        var nextTopic = await api.SendAsync<RetrospectiveIceBreakerStateDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{active.RetrospectiveId}/ice-breaker/next-topic",
            null,
            active.FacilitatorToken);
        var facilitatorEvent = await facilitatorReceived.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var guestEvent = await guestReceived.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // Assert
        Assert.That(deniedStart.Status, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(started.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(started.Body!.Data!.Status, Is.EqualTo(RetrospectiveStatus.IceBreaker));
        Assert.That(nextTopic.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(nextTopic.Body!.Data!.Topic, Is.Not.Null.And.Not.Empty);
        Assert.That(facilitatorEvent.Topic, Is.EqualTo(nextTopic.Body.Data.Topic));
        Assert.That(guestEvent.Topic, Is.EqualTo(nextTopic.Body.Data.Topic));
    }

    private static async Task<ActiveRetro> CreateActiveRetroAsync(
        TestApi api,
        AuthResponse facilitator,
        Guid teamId,
        string title)
    {
        var retro = await api.CreateRetrospectiveAsync(facilitator.Token, teamId, title);
        var facilitatorJoin = await api.JoinFacilitatorAsync(facilitator.Token, retro.Id);
        var detail = await api.SendAsync<RetrospectiveDetailDto>(
            HttpMethod.Get,
            $"/api/retrospectives/{retro.Id}",
            null,
            facilitatorJoin.Token);
        var columnId = detail.Body!.Data!.Columns[0].Id;
        var start = await api.SendAsync<RetrospectiveDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retro.Id}/start",
            null,
            facilitatorJoin.Token);
        Assert.That(start.Status, Is.EqualTo(HttpStatusCode.OK));

        var invitation = await api.SendAsync<InvitationResponse>(
            HttpMethod.Post,
            $"/api/retrospectives/{retro.Id}/invitation",
            null,
            facilitatorJoin.Token);
        var guestJoin = await api.SendAsync<JoinRetrospectiveResponse>(
            HttpMethod.Post,
            $"/api/invitations/{invitation.Body!.Data!.Token}/join",
            new JoinRetrospectiveRequest { IsAnonymous = true },
            null);
        Assert.That(guestJoin.Status, Is.EqualTo(HttpStatusCode.OK));

        return new ActiveRetro(retro.Id, facilitatorJoin.Token, guestJoin.Body!.Data!.Token, columnId);
    }

    private static async Task<HubConnection> ConnectAsync(TestApi api, string token, Guid retrospectiveId)
    {
        var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(api.Client.BaseAddress!, "/hubs/retrospectives"), options =>
            {
                options.HttpMessageHandlerFactory = _ => api.Factory.Server.CreateHandler();
                options.AccessTokenProvider = () => Task.FromResult<string?>(token);
                options.Transports = HttpTransportType.LongPolling;
            })
            .AddJsonProtocol(options =>
            {
                options.PayloadSerializerOptions.PropertyNameCaseInsensitive = true;
                options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            })
            .Build();

        await connection.StartAsync();
        await connection.InvokeAsync("JoinRetrospective", retrospectiveId);
        return connection;
    }

    private sealed record ActiveRetro(Guid RetrospectiveId, string FacilitatorToken, string GuestToken, Guid ColumnId);
}
