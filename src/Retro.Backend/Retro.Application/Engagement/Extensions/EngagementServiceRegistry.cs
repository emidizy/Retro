using Microsoft.Extensions.DependencyInjection;
using Retro.Application.Engagement.Interfaces;
using Retro.Application.Engagement.Services;

namespace Retro.Application.Engagement.Extensions;

public static class EngagementServiceRegistry
{
    public static IServiceCollection AddEngagementModule(this IServiceCollection services)
    {
        services.AddScoped<IReactionService, ReactionService>();
        services.AddScoped<IVoteService, VoteService>();
        return services;
    }
}
