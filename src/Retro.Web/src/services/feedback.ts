import type { FeedbackGroup, FeedbackItem, GroupWithFeedbackResponse } from '../models/feedback';
import { api } from './api';

export const createFeedback = (
  retrospectiveId: string,
  content: string,
  columnId: string,
  isAnonymous: boolean,
  isPrivate: boolean,
  token: string,
) =>
  api<FeedbackItem>(
    `/retrospectives/${retrospectiveId}/feedback`,
    { method: 'POST', body: JSON.stringify({ content, columnId, isAnonymous, isPrivate }) },
    token,
  );

export const updateFeedback = (feedbackId: string, content: string, isAnonymous: boolean, token: string) =>
  api<FeedbackItem>(`/feedback/${feedbackId}`, { method: 'PUT', body: JSON.stringify({ content, isAnonymous }) }, token);

export const deleteFeedback = (feedbackId: string, token: string) =>
  api<boolean>(`/feedback/${feedbackId}`, { method: 'DELETE' }, token);

export const setFeedbackPrivacy = (feedbackId: string, isPrivate: boolean, token: string) =>
  api<FeedbackItem>(
    `/feedback/${feedbackId}/privacy`,
    { method: 'PUT', body: JSON.stringify({ isPrivate }) },
    token,
  );

export const moveFeedback = (
  feedbackId: string,
  move: { columnId?: string; groupId?: string | null; removeFromGroup?: boolean },
  token: string,
) => api<FeedbackItem>(`/feedback/${feedbackId}/move`, { method: 'POST', body: JSON.stringify(move) }, token);

export const createGroup = (retrospectiveId: string, columnId: string, title: string, token: string) =>
  api<FeedbackGroup>(
    `/retrospectives/${retrospectiveId}/groups`,
    { method: 'POST', body: JSON.stringify({ columnId, title }) },
    token,
  );

export const groupFeedbackWith = (feedbackId: string, targetFeedbackId: string, token: string) =>
  api<GroupWithFeedbackResponse>(
    `/feedback/${feedbackId}/group-with`,
    { method: 'POST', body: JSON.stringify({ targetFeedbackId }) },
    token,
  );

export const updateGroup = (groupId: string, title: string, token: string) =>
  api<FeedbackGroup>(`/groups/${groupId}`, { method: 'PUT', body: JSON.stringify({ title }) }, token);

export const deleteGroup = (groupId: string, token: string) =>
  api<boolean>(`/groups/${groupId}`, { method: 'DELETE' }, token);

export const addFeedbackToGroup = (groupId: string, feedbackItemId: string, token: string) =>
  api<FeedbackItem>(`/groups/${groupId}/feedback`, { method: 'POST', body: JSON.stringify({ feedbackItemId }) }, token);
