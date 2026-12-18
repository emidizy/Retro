import type {
  TeamAccessScope,
  Workspace,
  WorkspaceMember,
  WorkspaceMemberPage,
  WorkspacePlan,
  WorkspaceRole,
} from '../models/workspaces';
import { api } from './api';

export const listWorkspaces = () => api<Workspace[]>('/workspaces');

export const createWorkspace = (name: string) =>
  api<Workspace>('/workspaces', { method: 'POST', body: JSON.stringify({ name }) });

export const getWorkspace = (workspaceId: string) =>
  api<Workspace>(`/workspaces/${workspaceId}`);

export const updateWorkspace = (workspaceId: string, name: string) =>
  api<Workspace>(`/workspaces/${workspaceId}`, { method: 'PUT', body: JSON.stringify({ name }) });

export const deleteWorkspace = (workspaceId: string) =>
  api<boolean>(`/workspaces/${workspaceId}`, { method: 'DELETE' });

export interface ListWorkspaceMembersParams {
  page?: number;
  pageSize?: number;
  search?: string;
}

export const getWorkspaceMembers = (workspaceId: string, params: ListWorkspaceMembersParams = {}) => {
  const query = new URLSearchParams({
    page: String(params.page ?? 1),
    pageSize: String(params.pageSize ?? 10),
  });
  const search = params.search?.trim();
  if (search) {
    query.set('search', search);
  }

  return api<WorkspaceMemberPage>(`/workspaces/${workspaceId}/members?${query.toString()}`);
};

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
