using Microsoft.Extensions.DependencyInjection;
using Retro.Application.ActionItems.Interfaces;
using Retro.Application.ActionItems.Services;
using Retro.Application.Engagement.Interfaces;
using Retro.Application.Engagement.Services;
using Retro.Application.Feedback.Interfaces;
using Retro.Application.Feedback.Services;
using Retro.Application.Identity.Interfaces;
using Retro.Application.Identity.Services;
using Retro.Application.Retrospectives.Interfaces;
using Retro.Application.Retrospectives.Services;
using Retro.Application.Summaries.Interfaces;
using Retro.Application.Summaries.Services;
using Retro.Application.Teams.Interfaces;
using Retro.Application.Teams.Services;
using Retro.Application.Workspaces.Interfaces;
using Retro.Application.Workspaces.Services;

namespace Retro.Application.Common;

public static class ServiceRegistry
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IPlanService, PlanService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IWorkspaceService, WorkspaceService>();
        services.AddScoped<ITeamService, TeamService>();
        services.AddScoped<IRetrospectiveAccessPolicy, RetrospectiveAccessPolicy>();
        services.AddScoped<IRetrospectiveService, RetrospectiveService>();
        services.AddScoped<IFeedbackService, FeedbackService>();
        services.AddScoped<IGroupService, GroupService>();
        services.AddScoped<IReactionService, ReactionService>();
        services.AddScoped<IVoteService, VoteService>();
        services.AddScoped<IActionItemService, ActionItemService>();
        services.AddScoped<ISummaryService, SummaryService>();
        services.AddScoped<IExportService, ExportService>();
        return services;
    }
}
