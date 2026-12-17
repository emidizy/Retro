export type WorkspacePlan = 'Free' | 'Pro';

export type WorkspaceRole = 'Owner' | 'Admin' | 'Member';

export interface Workspace {
  id: string;
  name: string;
  plan: WorkspacePlan;
  role: WorkspaceRole;
  memberCount: number;
  teamCount: number;
  createdAt: string;
}

export interface WorkspaceMember {
  id: string;
  email?: string | null;
  displayName: string;
  role: WorkspaceRole;
  joinedAt: string;
}
