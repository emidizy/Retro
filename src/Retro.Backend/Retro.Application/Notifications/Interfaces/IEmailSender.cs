using Retro.Application.Notifications.Models;

namespace Retro.Application.Notifications.Interfaces;

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
