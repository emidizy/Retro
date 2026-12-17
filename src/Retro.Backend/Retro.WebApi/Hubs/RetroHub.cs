using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Retro.Application.Common;
using Retro.Application.Dtos.Retrospectives;
using Retro.Application.Mappings;
using Retro.Application.Retrospectives;
using Retro.WebApi.Authentication;

namespace Retro.WebApi.Hubs;

[Authorize]
public sealed class RetroHub(
    IRetrospectiveAccessService accessService,
    IRetrospectiveNotifier notifier,
    IRetroDbContext db,
    RetroConnectionRegistry connections,
    ILogger<RetroHub> logger) : Hub
{
    public async Task JoinRetrospective(Guid retrospectiveId)
    {
        var caller = Context.User.ToCallerContext();
        var accessible = await accessService.GetAccessibleAsync(caller, retrospectiveId, Context.ConnectionAborted);
        if (!accessible.IsSuccess)
        {
            throw new HubException(accessible.Message ?? "Access to this retrospective was denied.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, RetroGroups.Retrospective(retrospectiveId), Context.ConnectionAborted);

        ParticipantDto? participantDto = null;
        if (caller.IsParticipantOf(retrospectiveId))
        {
            var participant = await db.Participants
                .SingleOrDefaultAsync(
                    p => p.Id == caller.ParticipantId && p.RetrospectiveId == retrospectiveId,
                    Context.ConnectionAborted);
            if (participant is not null)
            {
                participant.TouchPresence();
                await db.SaveChangesAsync(Context.ConnectionAborted);
                participantDto = participant.ToDto(accessible.Data!.CreatedByUserId, null);
            }
        }

        connections.AddOrUpdate(Context.ConnectionId, retrospectiveId, caller.IsParticipantOf(retrospectiveId) ? caller.ParticipantId : null);

        if (participantDto is not null)
        {
            await notifier.NotifyAsync(
                retrospectiveId,
                RetrospectiveEventType.ParticipantJoined,
                participantDto,
                Context.ConnectionAborted);
        }
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var info = connections.Remove(Context.ConnectionId);
        if (info?.ParticipantId is Guid participantId)
        {
            var hasOtherConnection = connections.HasOtherConnectionForParticipant(participantId, info.RetrospectiveId, Context.ConnectionId);
            if (!hasOtherConnection)
            {
                try
                {
                    var participant = await db.Participants
                        .AsNoTracking()
                        .Include(p => p.Retrospective)
                        .SingleOrDefaultAsync(p => p.Id == participantId && p.RetrospectiveId == info.RetrospectiveId);
                    if (participant is not null)
                    {
                        await notifier.NotifyAsync(
                            info.RetrospectiveId,
                            RetrospectiveEventType.ParticipantLeft,
                            participant.ToDto(participant.Retrospective.CreatedByUserId, null));
                    }
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Failed to broadcast participant leave for retrospective {RetrospectiveId}", info.RetrospectiveId);
                }
            }
        }

        await base.OnDisconnectedAsync(exception);
    }
}
