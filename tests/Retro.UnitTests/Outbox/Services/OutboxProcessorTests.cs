using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Retro.Application.Common;
using Retro.Application.Notifications.Interfaces;
using Retro.Application.Notifications.Models;
using Retro.Application.Notifications.Options;
using Retro.Application.Notifications.Services;
using Retro.Application.Outbox.Extensions;
using Retro.Application.Outbox.Interfaces;
using Retro.Application.Outbox.Messages;
using Retro.Application.Outbox.Options;
using Retro.Application.Outbox.Services;
using Retro.Domain.Outbox.Enums;

namespace Retro.UnitTests.Outbox.Services;

[TestFixture]
public sealed class OutboxProcessorTests
{
    [Test]
    public async Task ProcessPending_DispatchesEmailHandlerAndMarksMessageProcessed()
    {
        using var database = new TestDatabase();
        var sender = new RecordingEmailSender();
        using var provider = CreateProvider(database, sender, new OutboxOptions());
        using var scope = provider.CreateScope();
        var outbox = scope.ServiceProvider.GetRequiredService<IOutbox>();
        var processor = scope.ServiceProvider.GetRequiredService<IOutboxProcessor>();
        outbox.Enqueue(new SendEmailOutboxMessage(
            "member@test.local",
            "Member",
            "Subject",
            "Body"));
        await database.Context.SaveChangesAsync();

        var processed = await processor.ProcessPendingAsync();
        var message = await database.Context.OutboxMessages.SingleAsync();

        Assert.That(processed, Is.EqualTo(1));
        Assert.That(sender.Messages, Has.Count.EqualTo(1));
        Assert.That(sender.Messages[0].ToEmail, Is.EqualTo("member@test.local"));
        Assert.That(sender.Messages[0].FromAddress, Is.EqualTo("noreply@retro.test"));
        Assert.That(sender.Messages[0].FromName, Is.EqualTo("Retro Test"));
        Assert.That(message.Status, Is.EqualTo(OutboxStatus.Processed));
        Assert.That(message.Attempts, Is.EqualTo(0));
        Assert.That(message.ProcessedAt, Is.Not.Null);
        Assert.That(await processor.ProcessPendingAsync(), Is.EqualTo(0));
    }

    [Test]
    public async Task ProcessPending_RetriesHandlerFailureWithBackoff()
    {
        using var database = new TestDatabase();
        var sender = new RecordingEmailSender();
        using var provider = CreateProvider(database, sender, new OutboxOptions { MaxAttempts = 3, RetryDelaySeconds = 10 });
        using var scope = provider.CreateScope();
        var outbox = scope.ServiceProvider.GetRequiredService<IOutbox>();
        var processor = scope.ServiceProvider.GetRequiredService<IOutboxProcessor>();
        outbox.Enqueue(new FailingOutboxMessage("fail"));
        await database.Context.SaveChangesAsync();

        var processed = await processor.ProcessPendingAsync();
        var message = await database.Context.OutboxMessages.SingleAsync();

        Assert.That(processed, Is.EqualTo(1));
        Assert.That(message.Status, Is.EqualTo(OutboxStatus.Pending));
        Assert.That(message.Attempts, Is.EqualTo(1));
        Assert.That(message.LastError, Is.EqualTo("boom"));
        Assert.That(message.AvailableAt, Is.GreaterThan(DateTime.UtcNow));
    }

    [Test]
    public async Task ProcessPending_MarksUnknownMessageTypeFailedWithoutRetry()
    {
        using var database = new TestDatabase();
        var sender = new RecordingEmailSender();
        using var provider = CreateProvider(database, sender, new OutboxOptions { MaxAttempts = 5 });
        using var scope = provider.CreateScope();
        var outbox = scope.ServiceProvider.GetRequiredService<IOutbox>();
        var processor = scope.ServiceProvider.GetRequiredService<IOutboxProcessor>();
        outbox.Enqueue(new UnknownOutboxMessage());
        await database.Context.SaveChangesAsync();

        await processor.ProcessPendingAsync();
        var message = await database.Context.OutboxMessages.SingleAsync();

        Assert.That(message.Status, Is.EqualTo(OutboxStatus.Failed));
        Assert.That(message.Attempts, Is.EqualTo(1));
        Assert.That(message.LastError, Does.Contain("No outbox handler"));
    }

    private static ServiceProvider CreateProvider(
        TestDatabase database,
        RecordingEmailSender sender,
        OutboxOptions options)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IRetroDbContext>(database.Context);
        services.AddSingleton<IEmailSender>(sender);
        services.AddSingleton<IOptions<OutboxOptions>>(Options.Create(options));
        services.AddSingleton<IOptions<EmailOptions>>(Options.Create(new EmailOptions
        {
            FromAddress = "noreply@retro.test",
            FromName = "Retro Test",
            PublicBaseUrl = "https://retro.test"
        }));
        services.AddOutboxModule();
        services.AddOutboxHandler<SendEmailOutboxMessage, SendEmailOutboxHandler>();
        services.AddOutboxHandler<FailingOutboxMessage, FailingOutboxHandler>();
        return services.BuildServiceProvider();
    }

    private sealed class RecordingEmailSender : IEmailSender
    {
        public List<EmailMessage> Messages { get; } = [];

        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            Messages.Add(message);
            return Task.CompletedTask;
        }
    }

    private sealed record FailingOutboxMessage(string Value) : IOutboxMessage
    {
        public static string MessageType => "test.fail";
    }

    private sealed class FailingOutboxHandler : IOutboxHandler<FailingOutboxMessage>
    {
        public Task HandleAsync(FailingOutboxMessage message, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("boom");
    }

    private sealed record UnknownOutboxMessage : IOutboxMessage
    {
        public static string MessageType => "test.unknown";
    }
}
