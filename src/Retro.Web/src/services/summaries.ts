import type { RetrospectiveSummary } from '../models/summaries';
import { api, apiText } from './api';

export const getSummary = (retrospectiveId: string, token?: string) =>
  api<RetrospectiveSummary>(`/retrospectives/${retrospectiveId}/summary`, {}, token);

export const downloadMarkdown = (retrospectiveId: string, token?: string) =>
  apiText(`/retrospectives/${retrospectiveId}/export/markdown`, token);

export const downloadCsv = (retrospectiveId: string, token?: string) =>
  apiText(`/retrospectives/${retrospectiveId}/export/csv`, token);
