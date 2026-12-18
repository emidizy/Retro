using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Retro.Application.Common;
using Retro.Application.Outbox.Interfaces;
using Retro.Application.Outbox.Options;
using Retro.Domain.Outbox.Entities;
using Retro.Domain.Outbox.Enums;

namespace Retro.Application.Outbox.Services;

public sealed class OutboxProcessor(
    IRetroDbContext db,
    IServiceScopeFactory scopeFactory,
    IOptions<OutboxOptions> options,
    ILogger<OutboxProcessor> logger) : IOutboxProcessor
{
    public async Task<int> ProcessPendingAsync(CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var now = DateTime.UtcNow;
        var messages = await db.OutboxMessages
            .Where(message => message.Status == OutboxStatus.Pending && message.AvailableAt <= now)
            .OrderBy(message => message.CreatedAt)
            .ThenBy(message => message.Id)
            .Take(Math.Max(1, settings.BatchSize))
            .ToListAsync(cancellationToken);

        if (messages.Count == 0)
        {
            return 0;
        }

        var outcomes = new ConcurrentDictionary<Guid, DispatchOutcome>();
        await Parallel.ForEachAsync(
            messages,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = Math.Max(1, settings.MaxConcurrency),
                CancellationToken = cancellationToken
            },
            async (message, token) =>
            {
                outcomes[message.Id] = await DispatchAsync(message, token);
            });

        var maxAttempts = Math.Max(1, settings.MaxAttempts);
        var retryDelaySeconds = Math.Max(1, settings.RetryDelaySeconds);
        foreach (var message in messages)
        {
            if (!outcomes.TryGetValue(message.Id, out var outcome))
            {
                continue;
            }

            if (outcome.Success)
            {
                message.MarkProcessed();
                continue;
            }

            var attemptsAfterFailure = message.Attempts + 1;
            var delaySeconds = Math.Min(
                3600,
                retryDelaySeconds * Math.Pow(2, message.Attempts));
            message.RecordFailure(
                outcome.Error ?? "Outbox handler failed.",
                DateTime.UtcNow.AddSeconds(delaySeconds),
                !outcome.Retryable || attemptsAfterFailure >= maxAttempts);
        }

        await db.SaveChangesAsync(cancellationToken);
        return messages.Count;
    }

    private async Task<DispatchOutcome> DispatchAsync(
        OutboxMessage message,
        CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var handler = scope.ServiceProvider
            .GetServices<IOutboxHandler>()
            .FirstOrDefault(candidate => candidate.MessageType == message.MessageType);
        if (handler is null)
        {
            logger.LogWarning(
                "No outbox handler is registered for message type {MessageType}.",
                message.MessageType);
            return new DispatchOutcome(
                false,
                false,
                $"No outbox handler is registered for message type '{message.MessageType}'.");
        }

        try
        {
            await handler.HandleAsync(message, cancellationToken);
            return new DispatchOutcome(true, true, null);
        }
        catch (JsonException ex)
        {
            logger.LogError(
                ex,
                "Outbox payload for message {OutboxMessageId} could not be deserialized.",
                message.Id);
            return new DispatchOutcome(false, false, ex.Message);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Outbox message {OutboxMessageId} failed with type {MessageType}.",
                message.Id,
                message.MessageType);
            return new DispatchOutcome(false, true, ex.Message);
        }
    }

    private sealed record DispatchOutcome(bool Success, bool Retryable, string? Error);
}
