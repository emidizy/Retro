import type { ActionItem, ActionItemStatus } from '../models/action-items';
import { api } from './api';

export const createAction = (
  retrospectiveId: string,
  request: {
    description: string;
    feedbackItemId?: string | null;
    assignedToParticipantId?: string | null;
    dueDate?: string | null;
  },
  token: string,
) => api<ActionItem>(`/retrospectives/${retrospectiveId}/actions`, { method: 'POST', body: JSON.stringify(request) }, token);

export const updateAction = (
  actionId: string,
  request: {
    description: string;
    assignedToParticipantId?: string | null;
    dueDate?: string | null;
    status: ActionItemStatus;
  },
  token: string,
) => api<ActionItem>(`/actions/${actionId}`, { method: 'PUT', body: JSON.stringify(request) }, token);

export const deleteAction = (actionId: string, token: string) =>
  api<boolean>(`/actions/${actionId}`, { method: 'DELETE' }, token);
