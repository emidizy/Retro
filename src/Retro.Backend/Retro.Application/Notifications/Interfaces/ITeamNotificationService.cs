namespace Retro.Application.Notifications.Interfaces;

public interface ITeamNotificationService
{
    Task<int> NotifySessionStartedAsync(Guid retrospectiveId, CancellationToken cancellationToken = default);

    Task<int> NotifySummarySharedAsync(
        Guid retrospectiveId,
        IReadOnlyCollection<Guid> teamIds,
        Guid sharedByUserId,
        CancellationToken cancellationToken = default);
}
