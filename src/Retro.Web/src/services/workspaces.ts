import type { TeamAccessScope, Workspace, WorkspaceMember, WorkspacePlan, WorkspaceRole } from '../models/workspaces';
import { api } from './api';

export const listWorkspaces = () => api<Workspace[]>('/workspaces');

export const createWorkspace = (name: string) =>
  api<Workspace>('/workspaces', { method: 'POST', body: JSON.stringify({ name }) });

export const getWorkspaceMembers = (workspaceId: string) =>
  api<WorkspaceMember[]>(`/workspaces/${workspaceId}/members`);

export const addWorkspaceMember = (
  workspaceId: string,
  email: string,
  role: WorkspaceRole,
  teamAccessScope: TeamAccessScope,
  teamIds: string[],
) =>
  api<WorkspaceMember>(`/workspaces/${workspaceId}/members`, {
    method: 'POST',
    body: JSON.stringify({ email, role, teamAccessScope, teamIds }),
  });

export const removeWorkspaceMember = (workspaceId: string, memberId: string) =>
  api<boolean>(`/workspaces/${workspaceId}/members/${memberId}`, { method: 'DELETE' });

export const updateWorkspacePlan = (workspaceId: string, plan: WorkspacePlan) =>
  api<Workspace>(`/workspaces/${workspaceId}/plan`, { method: 'PUT', body: JSON.stringify({ plan }) });
