using System.Collections.Concurrent;

namespace Retro.WebApi.Hubs;

public sealed record RetroConnectionInfo(Guid RetrospectiveId, Guid? ParticipantId);

public sealed class RetroConnectionRegistry
{
    private readonly ConcurrentDictionary<string, RetroConnectionInfo> _connections = new();

    public void AddOrUpdate(string connectionId, Guid retrospectiveId, Guid? participantId)
        => _connections[connectionId] = new RetroConnectionInfo(retrospectiveId, participantId);

    public RetroConnectionInfo? Remove(string connectionId)
        => _connections.TryRemove(connectionId, out var info) ? info : null;

    public bool HasOtherConnectionForParticipant(Guid participantId, Guid retrospectiveId, string excludeConnectionId)
        => _connections.Any(entry =>
            entry.Key != excludeConnectionId &&
            entry.Value.RetrospectiveId == retrospectiveId &&
            entry.Value.ParticipantId == participantId);
}
