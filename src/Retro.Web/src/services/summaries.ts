import type { RetrospectiveSummary, ShareSummaryRequest, SummaryShareOptions } from '../models/summaries';
import { api, apiText } from './api';

export const getSummary = (retrospectiveId: string, token?: string) =>
  api<RetrospectiveSummary>(`/retrospectives/${retrospectiveId}/summary`, {}, token);

export const getSummaryShareOptions = (retrospectiveId: string, token?: string) =>
  api<SummaryShareOptions>(`/retrospectives/${retrospectiveId}/summary/share-options`, {}, token);

export const shareSummary = (retrospectiveId: string, request: ShareSummaryRequest, token?: string) =>
  api<SummaryShareOptions>(
    `/retrospectives/${retrospectiveId}/summary/share`,
    { method: 'POST', body: JSON.stringify(request) },
    token,
  );

export const downloadMarkdown = (retrospectiveId: string, token?: string) =>
  apiText(`/retrospectives/${retrospectiveId}/export/markdown`, token);

export const downloadCsv = (retrospectiveId: string, token?: string) =>
  apiText(`/retrospectives/${retrospectiveId}/export/csv`, token);
