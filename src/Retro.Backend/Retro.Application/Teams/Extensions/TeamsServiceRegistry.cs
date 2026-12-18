using Microsoft.Extensions.DependencyInjection;
using Retro.Application.Teams.Interfaces;
using Retro.Application.Teams.Services;

namespace Retro.Application.Teams.Extensions;

public static class TeamsServiceRegistry
{
    public static IServiceCollection AddTeamsModule(this IServiceCollection services)
    {
        services.AddScoped<ITeamAccessService, TeamAccessService>();
        services.AddScoped<ITeamService, TeamService>();
        return services;
    }
}
