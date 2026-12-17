import type { RetrospectiveColumn } from '../models/retrospectives';
import { api } from './api';

export const createColumn = (retrospectiveId: string, title: string, token: string) =>
  api<RetrospectiveColumn>(
    `/retrospectives/${retrospectiveId}/columns`,
    { method: 'POST', body: JSON.stringify({ title }) },
    token,
  );

export const updateColumn = (columnId: string, title: string, token: string) =>
  api<RetrospectiveColumn>(
    `/columns/${columnId}`,
    { method: 'PUT', body: JSON.stringify({ title }) },
    token,
  );

export const deleteColumn = (columnId: string, token: string) =>
  api<boolean>(`/columns/${columnId}`, { method: 'DELETE' }, token);

export const reorderColumns = (retrospectiveId: string, columnIds: string[], token: string) =>
  api<RetrospectiveColumn[]>(
    `/retrospectives/${retrospectiveId}/columns/order`,
    { method: 'PUT', body: JSON.stringify({ columnIds }) },
    token,
  );
