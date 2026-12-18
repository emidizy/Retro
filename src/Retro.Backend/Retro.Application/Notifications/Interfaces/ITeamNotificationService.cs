namespace Retro.Application.Notifications.Interfaces;

public interface ITeamNotificationService
{
    Task<int> EnqueueSessionStartedNotificationsAsync(
        Guid retrospectiveId,
        CancellationToken cancellationToken = default);

    Task<int> EnqueueSummarySharedNotificationsAsync(
        Guid retrospectiveId,
        IReadOnlyCollection<Guid> teamIds,
        Guid sharedByUserId,
        CancellationToken cancellationToken = default);
}
