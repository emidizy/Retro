using System.Text.Json;
using Retro.Application.Common;
using Retro.Application.Outbox.Interfaces;
using Retro.Application.Outbox.Messages;
using Retro.Application.Outbox.Serialization;
using Retro.Domain.Outbox.Entities;

namespace Retro.Application.Outbox.Services;

public sealed class Outbox(IRetroDbContext db) : IOutbox
{
    public OutboxMessage Enqueue<TMessage>(TMessage message, DateTime? availableAt = null)
        where TMessage : class, IOutboxMessage
    {
        var payload = JsonSerializer.Serialize(message, OutboxJson.Options);
        var entity = new OutboxMessage(
            TMessage.MessageType,
            payload,
            availableAt ?? DateTime.UtcNow);
        db.OutboxMessages.Add(entity);
        return entity;
    }
}
