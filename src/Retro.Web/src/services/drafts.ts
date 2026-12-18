import type { SaveDraftRequest, FeedbackDraft } from '../models/drafts';
import type { FeedbackItem } from '../models/feedback';
import { api } from './api';

export const listDrafts = (retrospectiveId: string, token: string) =>
  api<FeedbackDraft[]>(`/retrospectives/${retrospectiveId}/drafts`, {}, token);

export const createDraft = (retrospectiveId: string, request: SaveDraftRequest, token: string) =>
  api<FeedbackDraft>(
    `/retrospectives/${retrospectiveId}/drafts`,
    { method: 'POST', body: JSON.stringify(request) },
    token,
  );

export const updateDraft = (draftId: string, request: SaveDraftRequest, token: string) =>
  api<FeedbackDraft>(
    `/drafts/${draftId}`,
    { method: 'PUT', body: JSON.stringify(request) },
    token,
  );

export const deleteDraft = (draftId: string, token: string) =>
  api<boolean>(`/drafts/${draftId}`, { method: 'DELETE' }, token);

export const publishDraft = (draftId: string, token: string) =>
  api<FeedbackItem>(`/drafts/${draftId}/publish`, { method: 'POST' }, token);

export const publishAllDrafts = (retrospectiveId: string, token: string) =>
  api<FeedbackItem[]>(
    `/retrospectives/${retrospectiveId}/drafts/publish-all`,
    { method: 'POST' },
    token,
  );
