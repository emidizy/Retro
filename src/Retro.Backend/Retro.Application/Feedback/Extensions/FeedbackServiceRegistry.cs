using Microsoft.Extensions.DependencyInjection;
using Retro.Application.Feedback.Interfaces;
using Retro.Application.Feedback.Services;

namespace Retro.Application.Feedback.Extensions;

public static class FeedbackServiceRegistry
{
    public static IServiceCollection AddFeedbackModule(this IServiceCollection services)
    {
        services.AddScoped<IFeedbackService, FeedbackService>();
        services.AddScoped<IDraftService, DraftService>();
        services.AddScoped<IGroupService, GroupService>();
        return services;
    }
}
