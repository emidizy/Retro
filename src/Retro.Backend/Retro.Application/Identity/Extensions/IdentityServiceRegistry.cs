using Microsoft.Extensions.DependencyInjection;
using Retro.Application.Identity.Interfaces;
using Retro.Application.Identity.Services;

namespace Retro.Application.Identity.Extensions;

public static class IdentityServiceRegistry
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAccountRetentionService, AccountRetentionService>();
        return services;
    }
}
