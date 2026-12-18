using Microsoft.Extensions.DependencyInjection;
using Retro.Application.Outbox.Interfaces;
using Retro.Application.Outbox.Messages;
using Retro.Application.Outbox.Services;

namespace Retro.Application.Outbox.Extensions;

public static class OutboxServiceRegistry
{
    public static IServiceCollection AddOutboxModule(this IServiceCollection services)
    {
        services.AddScoped<IOutbox, Services.Outbox>();
        services.AddScoped<IOutboxProcessor, OutboxProcessor>();
        return services;
    }

    public static IServiceCollection AddOutboxHandler<TMessage, THandler>(this IServiceCollection services)
        where TMessage : class, IOutboxMessage
        where THandler : class, IOutboxHandler<TMessage>
    {
        services.AddScoped<IOutboxHandler<TMessage>, THandler>();
        services.AddScoped<IOutboxHandler, OutboxHandlerAdapter<TMessage>>();
        return services;
    }
}
