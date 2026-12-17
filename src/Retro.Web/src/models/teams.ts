import type { WorkspacePlan } from './workspaces';

export interface Team {
  id: string;
  workspaceId: string;
  workspaceName: string;
  workspacePlan: WorkspacePlan;
  name: string;
  createdAt: string;
}
