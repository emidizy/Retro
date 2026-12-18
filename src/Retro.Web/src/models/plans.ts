import type { WorkspacePlan } from './workspaces';

export interface PlanLimit {
  plan: WorkspacePlan;
  maxWorkspaces: number | null;
  maxTeamsPerWorkspace: number | null;
  maxMembersPerWorkspace: number | null;
  maxParticipantsPerRetrospective: number | null;
  historyDays: number | null;
  allowsNonClassicTemplates: boolean;
  allowsCustomColumns: boolean;
  allowsCsvExport: boolean;
  allowsTeamNotifications: boolean;
  allowsSummarySharing: boolean;
}
