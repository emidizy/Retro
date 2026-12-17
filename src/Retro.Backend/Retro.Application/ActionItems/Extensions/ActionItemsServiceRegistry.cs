using Microsoft.Extensions.DependencyInjection;
using Retro.Application.ActionItems.Interfaces;
using Retro.Application.ActionItems.Services;

namespace Retro.Application.ActionItems.Extensions;

public static class ActionItemsServiceRegistry
{
    public static IServiceCollection AddActionItemsModule(this IServiceCollection services)
    {
        services.AddScoped<IActionItemService, ActionItemService>();
        return services;
    }
}
