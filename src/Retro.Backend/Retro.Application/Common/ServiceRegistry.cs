using Microsoft.Extensions.DependencyInjection;
using Retro.Application.Accounts;
using Retro.Application.ActionItems;
using Retro.Application.Feedback;
using Retro.Application.Reactions;
using Retro.Application.Retrospectives;
using Retro.Application.Summaries;
using Retro.Application.Teams;
using Retro.Application.Voting;
using Retro.Application.Workspaces;

namespace Retro.Application.Common;

public static class ServiceRegistry
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IPlanService, PlanService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IWorkspaceService, WorkspaceService>();
        services.AddScoped<ITeamService, TeamService>();
        services.AddScoped<IRetrospectiveAccessService, RetrospectiveAccessService>();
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
