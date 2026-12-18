using Retro.Domain.Workspaces.Enums;

namespace Retro.Application.Workspaces.Dtos;

public sealed class PlanLimitDto
{
    public WorkspacePlan Plan { get; init; }

    public int? MaxWorkspaces { get; init; }

    public int? MaxTeamsPerWorkspace { get; init; }

    public int? MaxMembersPerWorkspace { get; init; }

    public int? MaxParticipantsPerRetrospective { get; init; }

    public int? HistoryDays { get; init; }

    public bool AllowsNonClassicTemplates { get; init; }

    public bool AllowsCustomColumns { get; init; }

    public bool AllowsCsvExport { get; init; }

    public bool AllowsTeamNotifications { get; init; }

    public bool AllowsSummarySharing { get; init; }
}
