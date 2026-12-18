using Microsoft.Extensions.DependencyInjection;
using Retro.Application.Workspaces.Interfaces;
using Retro.Application.Workspaces.Services;

namespace Retro.Application.Workspaces.Extensions;

public static class WorkspacesServiceRegistry
{
    public static IServiceCollection AddWorkspacesModule(this IServiceCollection services)
    {
        services.AddScoped<IPlanService, PlanService>();
        services.AddScoped<IWorkspaceService, WorkspaceService>();
        services.AddScoped<IWorkspaceInvitationService, WorkspaceInvitationService>();
        return services;
    }
}
