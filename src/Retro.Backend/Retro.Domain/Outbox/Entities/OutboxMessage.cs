using Retro.Domain.Common;
using Retro.Domain.Outbox.Enums;

namespace Retro.Domain.Outbox.Entities;

public sealed class OutboxMessage : BaseEntity
{
    private OutboxMessage()
    {
    }

    public OutboxMessage(string messageType, string payload, DateTime availableAt)
    {
        if (string.IsNullOrWhiteSpace(messageType))
        {
            throw new ArgumentException("Outbox message type is required.", nameof(messageType));
        }

        if (string.IsNullOrWhiteSpace(payload))
        {
            throw new ArgumentException("Outbox payload is required.", nameof(payload));
        }

        MessageType = messageType.Trim();
        Payload = payload;
        AvailableAt = availableAt;
        Status = OutboxStatus.Pending;
    }

    public string MessageType { get; private set; } = null!;

    public string Payload { get; private set; } = null!;

    public OutboxStatus Status { get; private set; }

    public int Attempts { get; private set; }

    public DateTime AvailableAt { get; private set; }

    public DateTime? ProcessedAt { get; private set; }

    public string? LastError { get; private set; }

    public void MarkProcessed()
    {
        Status = OutboxStatus.Processed;
        ProcessedAt = DateTime.UtcNow;
        LastError = null;
        Touch();
    }

    public void RecordFailure(string error, DateTime nextAttemptAt, bool isFinal)
    {
        Attempts++;
        var normalizedError = string.IsNullOrWhiteSpace(error) ? "Outbox handler failed." : error.Trim();
        LastError = normalizedError.Length > 2000 ? normalizedError[..2000] : normalizedError;
        AvailableAt = nextAttemptAt;
        Status = isFinal ? OutboxStatus.Failed : OutboxStatus.Pending;
        if (isFinal)
        {
            ProcessedAt = DateTime.UtcNow;
        }

        Touch();
    }
}
