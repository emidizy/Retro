import type { ReactionSummary, ReactionType } from '../models/engagement';
import { api } from './api';

export const addReaction = (feedbackId: string, reactionType: ReactionType, token: string) =>
  api<ReactionSummary>(
    `/feedback/${feedbackId}/reactions`,
    { method: 'POST', body: JSON.stringify({ reactionType }) },
    token,
  );

export const removeReaction = (feedbackId: string, reactionType: ReactionType, token: string) =>
  api<ReactionSummary>(`/feedback/${feedbackId}/reactions/${reactionType}`, { method: 'DELETE' }, token);

export const addVote = (feedbackId: string, token: string) =>
  api<number>(`/feedback/${feedbackId}/votes`, { method: 'POST' }, token);

export const removeVote = (feedbackId: string, token: string) =>
  api<number>(`/feedback/${feedbackId}/votes`, { method: 'DELETE' }, token);
