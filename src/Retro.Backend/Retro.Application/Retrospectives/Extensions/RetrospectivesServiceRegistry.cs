using Microsoft.Extensions.DependencyInjection;
using Retro.Application.Retrospectives.Interfaces;
using Retro.Application.Retrospectives.Services;

namespace Retro.Application.Retrospectives.Extensions;

public static class RetrospectivesServiceRegistry
{
    public static IServiceCollection AddRetrospectivesModule(this IServiceCollection services)
    {
        services.AddScoped<IRetrospectiveAccessPolicy, RetrospectiveAccessPolicy>();
        services.AddScoped<IRetrospectiveColumnService, RetrospectiveColumnService>();
        services.AddScoped<IRetrospectiveService, RetrospectiveService>();
        return services;
    }
}
