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

export interface WorkspaceInvitation {
  id: string;
  email: string;
  role: WorkspaceRole;
  teamAccessScope: TeamAccessScope;
  teamIds: string[];
  createdAt: string;
  expiresAt: string;
  emailSent: boolean;
  inviteLink?: string | null;
}

export interface WorkspaceInvitationPreview {
  workspaceName: string;
  email?: string | null;
  role: WorkspaceRole;
  expiresAt: string;
  emailMatches: boolean;
}

export interface AcceptWorkspaceInvitationResponse {
  workspaceId: string;
  workspaceName: string;
}
