using Microsoft.Extensions.Logging;
using Retro.Application.Notifications.Interfaces;
using Retro.Application.Notifications.Models;

namespace Retro.Application.Notifications.Services;

/// <summary>
/// Development/default email sender until a paid provider is configured.
/// Logs messages instead of sending them externally.
/// </summary>
public sealed class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Email preview: To={ToEmail} ({ToDisplayName}), From={FromAddress}, Subject={Subject}, Body={Body}",
            message.ToEmail,
            message.ToDisplayName,
            message.FromAddress,
            message.Subject,
            message.TextBody);
        return Task.CompletedTask;
    }
}
