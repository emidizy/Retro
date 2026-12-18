using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Retro.Application.Notifications.Interfaces;
using Retro.Application.Notifications.Services;
using Retro.Application.Outbox.Extensions;
using Retro.Application.Outbox.Messages;

namespace Retro.Application.Notifications.Extensions;

public static class NotificationsServiceRegistry
{
    public static IServiceCollection AddNotificationsModule(this IServiceCollection services)
    {
        services.TryAddScoped<IEmailSender, LoggingEmailSender>();
        services.AddScoped<ITeamNotificationService, TeamNotificationService>();
        services.AddOutboxHandler<SendEmailOutboxMessage, SendEmailOutboxHandler>();
        return services;
    }
}
