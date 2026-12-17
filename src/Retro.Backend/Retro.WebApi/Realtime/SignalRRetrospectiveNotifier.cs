using Microsoft.AspNetCore.SignalR;
using Retro.Application.Common;
using Retro.WebApi.Hubs;

namespace Retro.WebApi.Realtime;

public sealed class SignalRRetrospectiveNotifier(IHubContext<RetroHub> hubContext) : IRetrospectiveNotifier
{
    public Task NotifyAsync(
        Guid retrospectiveId,
        RetrospectiveEventType eventType,
        object payload,
        CancellationToken cancellationToken = default)
        => hubContext.Clients
            .Group(RetroGroups.Retrospective(retrospectiveId))
            .SendAsync(eventType.ToString(), payload, cancellationToken);
}
