using Microsoft.AspNetCore.SignalR;
using NUnit.Framework;
using Retro.Application.Realtime;
using Retro.WebApi.Hubs;
using Retro.WebApi.Realtime;

namespace Retro.UnitTests.Realtime;

public class SignalRRetrospectiveNotifierTests
{
    [Test]
    public async Task AllNotifications_SendExpectedEventNamesToRetrospectiveGroup()
    {
        // Arrange
        var context = new FakeHubContext();
        var notifier = new SignalRRetrospectiveNotifier(context);
        var retrospectiveId = Guid.NewGuid();

        // Act
        await notifier.ParticipantJoinedAsync(retrospectiveId, null!);
        await notifier.ParticipantLeftAsync(retrospectiveId, null!);
        await notifier.ColumnCreatedAsync(retrospectiveId, null!);
        await notifier.ColumnUpdatedAsync(retrospectiveId, null!);
        await notifier.ColumnDeletedAsync(retrospectiveId, null!);
        await notifier.ColumnsReorderedAsync(retrospectiveId, null!);
        await notifier.FeedbackCreatedAsync(retrospectiveId, null!);
        await notifier.FeedbackUpdatedAsync(retrospectiveId, null!);
        await notifier.FeedbackDeletedAsync(retrospectiveId, null!);
        await notifier.FeedbackGroupCreatedAsync(retrospectiveId, null!);
        await notifier.FeedbackGroupUpdatedAsync(retrospectiveId, null!);
        await notifier.FeedbackGroupDeletedAsync(retrospectiveId, null!);
        await notifier.FeedbackMovedAsync(retrospectiveId, null!);
        await notifier.ReactionAddedAsync(retrospectiveId, null!);
        await notifier.ReactionRemovedAsync(retrospectiveId, null!);
        await notifier.VoteAddedAsync(retrospectiveId, null!);
        await notifier.VoteRemovedAsync(retrospectiveId, null!);
        await notifier.ActionItemCreatedAsync(retrospectiveId, null!);
        await notifier.ActionItemUpdatedAsync(retrospectiveId, null!);
        await notifier.ActionItemDeletedAsync(retrospectiveId, null!);
        await notifier.RetrospectiveStatusChangedAsync(retrospectiveId, null!);

        // Assert
        var expectedGroup = RetroGroups.Retrospective(retrospectiveId);
        var expectedEvents = new[]
        {
            "ParticipantJoined",
            "ParticipantLeft",
            "ColumnCreated",
            "ColumnUpdated",
            "ColumnDeleted",
            "ColumnsReordered",
            "FeedbackCreated",
            "FeedbackUpdated",
            "FeedbackDeleted",
            "FeedbackGroupCreated",
            "FeedbackGroupUpdated",
            "FeedbackGroupDeleted",
            "FeedbackMoved",
            "ReactionAdded",
            "ReactionRemoved",
            "VoteAdded",
            "VoteRemoved",
            "ActionItemCreated",
            "ActionItemUpdated",
            "ActionItemDeleted",
            "RetrospectiveStatusChanged"
        };

        Assert.That(context.Clients.Sent.Select(x => x.Group), Is.All.EqualTo(expectedGroup));
        Assert.That(context.Clients.Sent.Select(x => x.Method), Is.EqualTo(expectedEvents));
    }

    private sealed class FakeHubContext : IHubContext<RetroHub>
    {
        public FakeHubClients Clients { get; } = new();

        IHubClients IHubContext<RetroHub>.Clients => Clients;

        public IGroupManager Groups => throw new NotSupportedException();
    }

    private sealed class FakeHubClients : IHubClients
    {
        public List<(string Group, string Method, object?[] Args)> Sent { get; } = [];

        public IClientProxy All => throw new NotSupportedException();

        public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => throw new NotSupportedException();

        public IClientProxy Client(string connectionId) => throw new NotSupportedException();

        public IClientProxy Clients(IReadOnlyList<string> connectionIds) => throw new NotSupportedException();

        public IClientProxy Group(string groupName) => new FakeClientProxy(this, groupName);

        public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => throw new NotSupportedException();

        public IClientProxy Groups(IReadOnlyList<string> groupNames) => throw new NotSupportedException();

        public IClientProxy User(string userId) => throw new NotSupportedException();

        public IClientProxy Users(IReadOnlyList<string> userIds) => throw new NotSupportedException();
    }

    private sealed class FakeClientProxy(FakeHubClients owner, string group) : IClientProxy
    {
        public Task SendCoreAsync(string method, object?[]? args, CancellationToken cancellationToken = default)
        {
            owner.Sent.Add((group, method, args ?? []));
            return Task.CompletedTask;
        }
    }
}
