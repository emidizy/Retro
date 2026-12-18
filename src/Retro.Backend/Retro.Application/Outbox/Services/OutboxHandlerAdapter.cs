using System.Text.Json;
using Retro.Application.Outbox.Interfaces;
using Retro.Application.Outbox.Messages;
using Retro.Application.Outbox.Serialization;
using Retro.Domain.Outbox.Entities;

namespace Retro.Application.Outbox.Services;

public sealed class OutboxHandlerAdapter<TMessage>(IOutboxHandler<TMessage> handler) : IOutboxHandler
    where TMessage : class, IOutboxMessage
{
    public string MessageType => TMessage.MessageType;

    public async Task HandleAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        var payload = JsonSerializer.Deserialize<TMessage>(message.Payload, OutboxJson.Options)
            ?? throw new JsonException($"Outbox payload for '{MessageType}' could not be deserialized.");
        await handler.HandleAsync(payload, cancellationToken);
    }
}
