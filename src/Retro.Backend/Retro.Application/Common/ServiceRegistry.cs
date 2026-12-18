using Microsoft.Extensions.DependencyInjection;
using Retro.Application.ActionItems.Extensions;
using Retro.Application.Engagement.Extensions;
using Retro.Application.Feedback.Extensions;
using Retro.Application.Identity.Extensions;
using Retro.Application.Notifications.Extensions;
using Retro.Application.Outbox.Extensions;
using Retro.Application.Retrospectives.Extensions;
using Retro.Application.Summaries.Extensions;
using Retro.Application.Teams.Extensions;
using Retro.Application.Workspaces.Extensions;

namespace Retro.Application.Common;

public static class ServiceRegistry
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
        => services
            .AddOutboxModule()
            .AddIdentityModule()
            .AddWorkspacesModule()
            .AddTeamsModule()
            .AddNotificationsModule()
            .AddRetrospectivesModule()
            .AddFeedbackModule()
            .AddEngagementModule()
            .AddActionItemsModule()
            .AddSummariesModule();
}
