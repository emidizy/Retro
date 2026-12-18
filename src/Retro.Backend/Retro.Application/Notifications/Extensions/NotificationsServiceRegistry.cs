using Microsoft.Extensions.DependencyInjection;
using Retro.Application.Notifications.Interfaces;
using Retro.Application.Notifications.Services;
using Retro.Application.Outbox.Extensions;
using Retro.Application.Outbox.Messages;

namespace Retro.Application.Notifications.Extensions;

public static class NotificationsServiceRegistry
{
    public static IServiceCollection AddNotificationsModule(this IServiceCollection services)
    {
        services.AddScoped<IEmailSender, LoggingEmailSender>();
        services.AddScoped<ITeamNotificationService, TeamNotificationService>();
        services.AddOutboxHandler<SendEmailOutboxMessage, SendEmailOutboxHandler>();
        return services;
    }
}
