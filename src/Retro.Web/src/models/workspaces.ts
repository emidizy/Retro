export type WorkspacePlan = 'Free' | 'Pro';

export type WorkspaceRole = 'Owner' | 'Admin' | 'Member';

export type TeamAccessScope = 'SelectedTeams' | 'AllTeams';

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
  teamAccessScope: TeamAccessScope;
  teamIds: string[];
  isCurrentUser: boolean;
  joinedAt: string;
}

export interface WorkspaceMemberPage {
  items: WorkspaceMember[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}
