using Microsoft.AspNetCore.SignalR;
using Retro.Application.ActionItems.Dtos;
using Retro.Application.Feedback.Dtos;
using Retro.Application.Realtime;
using Retro.Application.Realtime.Interfaces;
using Retro.Application.Realtime.Dtos;
using Retro.Application.Retrospectives.Dtos;
using Retro.WebApi.Hubs;

namespace Retro.WebApi.Realtime;

public sealed class SignalRRetrospectiveNotifier(IHubContext<RetroHub> hubContext) : IRetrospectiveNotifier
{
    public Task ParticipantJoinedAsync(Guid retrospectiveId, ParticipantDto participant, CancellationToken cancellationToken = default)
        => SendAsync(retrospectiveId, "ParticipantJoined", participant, cancellationToken);

    public Task ParticipantLeftAsync(Guid retrospectiveId, ParticipantDto participant, CancellationToken cancellationToken = default)
        => SendAsync(retrospectiveId, "ParticipantLeft", participant, cancellationToken);

    public Task ColumnCreatedAsync(Guid retrospectiveId, RetrospectiveColumnDto column, CancellationToken cancellationToken = default)
        => SendAsync(retrospectiveId, "ColumnCreated", column, cancellationToken);

    public Task ColumnUpdatedAsync(Guid retrospectiveId, RetrospectiveColumnDto column, CancellationToken cancellationToken = default)
        => SendAsync(retrospectiveId, "ColumnUpdated", column, cancellationToken);

    public Task ColumnDeletedAsync(Guid retrospectiveId, ColumnDeletedEvent payload, CancellationToken cancellationToken = default)
        => SendAsync(retrospectiveId, "ColumnDeleted", payload, cancellationToken);

    public Task ColumnsReorderedAsync(Guid retrospectiveId, IReadOnlyList<RetrospectiveColumnDto> columns, CancellationToken cancellationToken = default)
        => SendAsync(retrospectiveId, "ColumnsReordered", columns, cancellationToken);

    public Task FeedbackCreatedAsync(Guid retrospectiveId, FeedbackDto feedback, CancellationToken cancellationToken = default)
        => SendAsync(retrospectiveId, "FeedbackCreated", feedback, cancellationToken);

    public Task FeedbackUpdatedAsync(Guid retrospectiveId, FeedbackDto feedback, CancellationToken cancellationToken = default)
        => SendAsync(retrospectiveId, "FeedbackUpdated", feedback, cancellationToken);

    public Task FeedbackDeletedAsync(Guid retrospectiveId, FeedbackDeletedEvent payload, CancellationToken cancellationToken = default)
        => SendAsync(retrospectiveId, "FeedbackDeleted", payload, cancellationToken);

    public Task FeedbackGroupCreatedAsync(Guid retrospectiveId, FeedbackGroupDto group, CancellationToken cancellationToken = default)
        => SendAsync(retrospectiveId, "FeedbackGroupCreated", group, cancellationToken);

    public Task FeedbackGroupUpdatedAsync(Guid retrospectiveId, FeedbackGroupDto group, CancellationToken cancellationToken = default)
        => SendAsync(retrospectiveId, "FeedbackGroupUpdated", group, cancellationToken);

    public Task FeedbackGroupDeletedAsync(Guid retrospectiveId, FeedbackGroupDeletedEvent payload, CancellationToken cancellationToken = default)
        => SendAsync(retrospectiveId, "FeedbackGroupDeleted", payload, cancellationToken);

    public Task FeedbackMovedAsync(Guid retrospectiveId, FeedbackDto feedback, CancellationToken cancellationToken = default)
        => SendAsync(retrospectiveId, "FeedbackMoved", feedback, cancellationToken);

    public Task ReactionAddedAsync(Guid retrospectiveId, ReactionChangedEvent payload, CancellationToken cancellationToken = default)
        => SendAsync(retrospectiveId, "ReactionAdded", payload, cancellationToken);

    public Task ReactionRemovedAsync(Guid retrospectiveId, ReactionChangedEvent payload, CancellationToken cancellationToken = default)
        => SendAsync(retrospectiveId, "ReactionRemoved", payload, cancellationToken);

    public Task VoteAddedAsync(Guid retrospectiveId, VoteChangedEvent payload, CancellationToken cancellationToken = default)
        => SendAsync(retrospectiveId, "VoteAdded", payload, cancellationToken);

    public Task VoteRemovedAsync(Guid retrospectiveId, VoteChangedEvent payload, CancellationToken cancellationToken = default)
        => SendAsync(retrospectiveId, "VoteRemoved", payload, cancellationToken);

    public Task ActionItemCreatedAsync(Guid retrospectiveId, ActionItemDto actionItem, CancellationToken cancellationToken = default)
        => SendAsync(retrospectiveId, "ActionItemCreated", actionItem, cancellationToken);

    public Task ActionItemUpdatedAsync(Guid retrospectiveId, ActionItemDto actionItem, CancellationToken cancellationToken = default)
        => SendAsync(retrospectiveId, "ActionItemUpdated", actionItem, cancellationToken);

    public Task ActionItemDeletedAsync(Guid retrospectiveId, ActionItemDeletedEvent payload, CancellationToken cancellationToken = default)
        => SendAsync(retrospectiveId, "ActionItemDeleted", payload, cancellationToken);

    public Task RetrospectiveStatusChangedAsync(Guid retrospectiveId, RetrospectiveStatusChangedEvent payload, CancellationToken cancellationToken = default)
        => SendAsync(retrospectiveId, "RetrospectiveStatusChanged", payload, cancellationToken);

    public Task ReviewStateChangedAsync(Guid retrospectiveId, RetrospectiveReviewStateDto state, CancellationToken cancellationToken = default)
        => SendAsync(retrospectiveId, "ReviewStateChanged", state, cancellationToken);

    public Task IceBreakerStateChangedAsync(Guid retrospectiveId, RetrospectiveIceBreakerStateDto state, CancellationToken cancellationToken = default)
        => SendAsync(retrospectiveId, "IceBreakerStateChanged", state, cancellationToken);

    private Task SendAsync(Guid retrospectiveId, string eventName, object payload, CancellationToken cancellationToken)
        => hubContext.Clients
            .Group(RetroGroups.Retrospective(retrospectiveId))
            .SendAsync(eventName, payload, cancellationToken);
}
