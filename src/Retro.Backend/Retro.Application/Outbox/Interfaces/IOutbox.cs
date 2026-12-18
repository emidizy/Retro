using Retro.Application.Outbox.Messages;
using Retro.Domain.Outbox.Entities;

namespace Retro.Application.Outbox.Interfaces;

public interface IOutbox
{
    OutboxMessage Enqueue<TMessage>(TMessage message, DateTime? availableAt = null)
        where TMessage : class, IOutboxMessage;
}
