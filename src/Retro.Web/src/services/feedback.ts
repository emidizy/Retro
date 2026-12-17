import type { FeedbackCategory, FeedbackGroup, FeedbackItem } from '../models/feedback';
import { api } from './api';

export const createFeedback = (
  retrospectiveId: string,
  content: string,
  category: FeedbackCategory,
  isAnonymous: boolean,
  token: string,
) =>
  api<FeedbackItem>(
    `/retrospectives/${retrospectiveId}/feedback`,
    { method: 'POST', body: JSON.stringify({ content, category, isAnonymous }) },
    token,
  );

export const updateFeedback = (feedbackId: string, content: string, isAnonymous: boolean, token: string) =>
  api<FeedbackItem>(`/feedback/${feedbackId}`, { method: 'PUT', body: JSON.stringify({ content, isAnonymous }) }, token);

export const deleteFeedback = (feedbackId: string, token: string) =>
  api<boolean>(`/feedback/${feedbackId}`, { method: 'DELETE' }, token);

export const moveFeedback = (
  feedbackId: string,
  move: { category?: FeedbackCategory; groupId?: string | null; removeFromGroup?: boolean },
  token: string,
) => api<FeedbackItem>(`/feedback/${feedbackId}/move`, { method: 'POST', body: JSON.stringify(move) }, token);

export const createGroup = (retrospectiveId: string, title: string, token: string) =>
  api<FeedbackGroup>(`/retrospectives/${retrospectiveId}/groups`, { method: 'POST', body: JSON.stringify({ title }) }, token);

export const updateGroup = (groupId: string, title: string, token: string) =>
  api<FeedbackGroup>(`/groups/${groupId}`, { method: 'PUT', body: JSON.stringify({ title }) }, token);

export const deleteGroup = (groupId: string, token: string) =>
  api<boolean>(`/groups/${groupId}`, { method: 'DELETE' }, token);

export const addFeedbackToGroup = (groupId: string, feedbackItemId: string, token: string) =>
  api<FeedbackItem>(`/groups/${groupId}/feedback`, { method: 'POST', body: JSON.stringify({ feedbackItemId }) }, token);
