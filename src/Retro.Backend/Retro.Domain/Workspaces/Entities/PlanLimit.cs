using Retro.Domain.Workspaces.Enums;

namespace Retro.Domain.Workspaces.Entities;

public sealed class PlanLimit
{
    private PlanLimit()
    {
    }

    public PlanLimit(
        WorkspacePlan plan,
        int? maxWorkspaces,
        int? maxTeamsPerWorkspace,
        int? maxMembersPerWorkspace,
        int? maxParticipantsPerRetrospective,
        int? historyDays,
        bool allowsNonClassicTemplates,
        bool allowsCustomColumns,
        bool allowsCsvExport,
        bool allowsTeamNotifications,
        bool allowsSummarySharing)
    {
        Plan = plan;
        MaxWorkspaces = maxWorkspaces;
        MaxTeamsPerWorkspace = maxTeamsPerWorkspace;
        MaxMembersPerWorkspace = maxMembersPerWorkspace;
        MaxParticipantsPerRetrospective = maxParticipantsPerRetrospective;
        HistoryDays = historyDays;
        AllowsNonClassicTemplates = allowsNonClassicTemplates;
        AllowsCustomColumns = allowsCustomColumns;
        AllowsCsvExport = allowsCsvExport;
        AllowsTeamNotifications = allowsTeamNotifications;
        AllowsSummarySharing = allowsSummarySharing;
    }

    public WorkspacePlan Plan { get; private set; }

    public int? MaxWorkspaces { get; private set; }

    public int? MaxTeamsPerWorkspace { get; private set; }

    public int? MaxMembersPerWorkspace { get; private set; }

    public int? MaxParticipantsPerRetrospective { get; private set; }

    public int? HistoryDays { get; private set; }

    public bool AllowsNonClassicTemplates { get; private set; }

    public bool AllowsCustomColumns { get; private set; }

    public bool AllowsCsvExport { get; private set; }

    public bool AllowsTeamNotifications { get; private set; }

    public bool AllowsSummarySharing { get; private set; }
}
