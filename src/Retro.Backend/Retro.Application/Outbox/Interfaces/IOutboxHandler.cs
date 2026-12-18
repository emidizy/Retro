using Retro.Application.Outbox.Messages;
using Retro.Domain.Outbox.Entities;

namespace Retro.Application.Outbox.Interfaces;

public interface IOutboxHandler
{
    string MessageType { get; }

    Task HandleAsync(OutboxMessage message, CancellationToken cancellationToken = default);
}

public interface IOutboxHandler<in TMessage>
    where TMessage : class, IOutboxMessage
{
    Task HandleAsync(TMessage message, CancellationToken cancellationToken = default);
}
