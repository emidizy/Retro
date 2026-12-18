namespace Retro.Application.Outbox.Messages;

public interface IOutboxMessage
{
    static abstract string MessageType { get; }
}
