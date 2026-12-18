import type { Team } from '../models/teams';
import { api } from './api';

export const listTeams = () => api<Team[]>('/teams');

export const getTeam = (teamId: string) => api<Team>(`/teams/${teamId}`);

export const createTeam = (workspaceId: string, name: string) =>
  api<Team>('/teams', { method: 'POST', body: JSON.stringify({ workspaceId, name }) });

export const updateTeam = (teamId: string, name: string) =>
  api<Team>(`/teams/${teamId}`, { method: 'PUT', body: JSON.stringify({ name }) });

export const deleteTeam = (teamId: string) => api<boolean>(`/teams/${teamId}`, { method: 'DELETE' });
