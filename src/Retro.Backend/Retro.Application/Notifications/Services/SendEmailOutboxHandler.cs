using Microsoft.Extensions.Options;
using Retro.Application.Notifications.Interfaces;
using Retro.Application.Notifications.Models;
using Retro.Application.Notifications.Options;
using Retro.Application.Outbox.Interfaces;
using Retro.Application.Outbox.Messages;

namespace Retro.Application.Notifications.Services;

public sealed class SendEmailOutboxHandler(
    IEmailSender emailSender,
    IOptions<EmailOptions> emailOptions) : IOutboxHandler<SendEmailOutboxMessage>
{
    public Task HandleAsync(SendEmailOutboxMessage message, CancellationToken cancellationToken = default)
        => emailSender.SendAsync(
            new EmailMessage(
                message.ToEmail,
                message.ToDisplayName,
                emailOptions.Value.FromAddress,
                message.Subject,
                message.TextBody,
                emailOptions.Value.FromName),
            cancellationToken);
}
