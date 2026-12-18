using Retro.Application.ActionItems.Dtos;
using Retro.Application.Feedback.Dtos;
using Retro.Application.Realtime.Dtos;
using Retro.Application.Retrospectives.Dtos;

namespace Retro.Application.Realtime.Interfaces;

public interface IRetrospectiveNotifier
{
    Task ParticipantJoinedAsync(Guid retrospectiveId, ParticipantDto participant, CancellationToken cancellationToken = default);

    Task ParticipantLeftAsync(Guid retrospectiveId, ParticipantDto participant, CancellationToken cancellationToken = default);

    Task ColumnCreatedAsync(Guid retrospectiveId, RetrospectiveColumnDto column, CancellationToken cancellationToken = default);

    Task ColumnUpdatedAsync(Guid retrospectiveId, RetrospectiveColumnDto column, CancellationToken cancellationToken = default);

    Task ColumnDeletedAsync(Guid retrospectiveId, ColumnDeletedEvent payload, CancellationToken cancellationToken = default);

    Task ColumnsReorderedAsync(Guid retrospectiveId, IReadOnlyList<RetrospectiveColumnDto> columns, CancellationToken cancellationToken = default);

    Task FeedbackCreatedAsync(Guid retrospectiveId, FeedbackDto feedback, CancellationToken cancellationToken = default);

    Task FeedbackUpdatedAsync(Guid retrospectiveId, FeedbackDto feedback, CancellationToken cancellationToken = default);

    Task FeedbackDeletedAsync(Guid retrospectiveId, FeedbackDeletedEvent payload, CancellationToken cancellationToken = default);

    Task FeedbackGroupCreatedAsync(Guid retrospectiveId, FeedbackGroupDto group, CancellationToken cancellationToken = default);

    Task FeedbackGroupUpdatedAsync(Guid retrospectiveId, FeedbackGroupDto group, CancellationToken cancellationToken = default);

    Task FeedbackGroupDeletedAsync(Guid retrospectiveId, FeedbackGroupDeletedEvent payload, CancellationToken cancellationToken = default);

    Task FeedbackMovedAsync(Guid retrospectiveId, FeedbackDto feedback, CancellationToken cancellationToken = default);

    Task ReactionAddedAsync(Guid retrospectiveId, ReactionChangedEvent payload, CancellationToken cancellationToken = default);

    Task ReactionRemovedAsync(Guid retrospectiveId, ReactionChangedEvent payload, CancellationToken cancellationToken = default);

    Task VoteAddedAsync(Guid retrospectiveId, VoteChangedEvent payload, CancellationToken cancellationToken = default);

    Task VoteRemovedAsync(Guid retrospectiveId, VoteChangedEvent payload, CancellationToken cancellationToken = default);

    Task ActionItemCreatedAsync(Guid retrospectiveId, ActionItemDto actionItem, CancellationToken cancellationToken = default);

    Task ActionItemUpdatedAsync(Guid retrospectiveId, ActionItemDto actionItem, CancellationToken cancellationToken = default);

    Task ActionItemDeletedAsync(Guid retrospectiveId, ActionItemDeletedEvent payload, CancellationToken cancellationToken = default);

    Task RetrospectiveStatusChangedAsync(Guid retrospectiveId, RetrospectiveStatusChangedEvent payload, CancellationToken cancellationToken = default);

    Task ReviewStateChangedAsync(Guid retrospectiveId, RetrospectiveReviewStateDto state, CancellationToken cancellationToken = default);

    Task IceBreakerStateChangedAsync(Guid retrospectiveId, RetrospectiveIceBreakerStateDto state, CancellationToken cancellationToken = default);
}
