import type {
  IceBreakerState,
  InvitationResponse,
  JoinRetrospectiveRequest,
  JoinRetrospectiveResponse,
  Retrospective,
  RetrospectiveDetail,
  RetrospectivePage,
  RetrospectiveStatus,
  RetrospectiveTemplate,
  ReviewFilterType,
  ReviewState,
} from '../models/retrospectives';
import { api } from './api';

export interface ListRetrospectivesParams {
  page?: number;
  pageSize?: number;
  search?: string;
  status?: RetrospectiveStatus | '';
  from?: string;
  to?: string;
}

export const listRetrospectives = (teamId: string, params: ListRetrospectivesParams = {}) => {
  const query = new URLSearchParams({
    page: String(params.page ?? 1),
    pageSize: String(params.pageSize ?? 10),
  });
  const search = params.search?.trim();
  if (search) {
    query.set('search', search);
  }
  if (params.status) {
    query.set('status', params.status);
  }
  if (params.from) {
    query.set('from', params.from);
  }
  if (params.to) {
    query.set('to', params.to);
  }

  return api<RetrospectivePage>(`/teams/${teamId}/retrospectives?${query.toString()}`);
};

export const createRetrospective = (teamId: string, title: string, templateType: RetrospectiveTemplate) =>
  api<Retrospective>(`/teams/${teamId}/retrospectives`, {
    method: 'POST',
    body: JSON.stringify({ title, templateType }),
  });

export const getRetrospective = (retrospectiveId: string, token?: string) =>
  api<RetrospectiveDetail>(`/retrospectives/${retrospectiveId}`, {}, token);

export const updateRetrospective = (
  retrospectiveId: string,
  request: { title?: string; templateType?: RetrospectiveTemplate; votesPerParticipant?: number },
  token?: string,
) => api<Retrospective>(`/retrospectives/${retrospectiveId}`, { method: 'PUT', body: JSON.stringify(request) }, token);

export const startRetrospective = (retrospectiveId: string, token?: string) =>
  api<Retrospective>(`/retrospectives/${retrospectiveId}/start`, { method: 'POST' }, token);

export const startIceBreaker = (retrospectiveId: string, token?: string) =>
  api<Retrospective>(`/retrospectives/${retrospectiveId}/ice-breaker`, { method: 'POST' }, token);

export const nextIceBreakerTopic = (retrospectiveId: string, token?: string) =>
  api<IceBreakerState>(`/retrospectives/${retrospectiveId}/ice-breaker/next-topic`, { method: 'POST' }, token);

export const nextIceBreakerSpeaker = (retrospectiveId: string, token?: string) =>
  api<IceBreakerState>(`/retrospectives/${retrospectiveId}/ice-breaker/next-speaker`, { method: 'POST' }, token);

export const discussRetrospective = (retrospectiveId: string, token?: string) =>
  api<Retrospective>(`/retrospectives/${retrospectiveId}/discuss`, { method: 'POST' }, token);

export const completeRetrospective = (retrospectiveId: string, token?: string) =>
  api<Retrospective>(`/retrospectives/${retrospectiveId}/complete`, { method: 'POST' }, token);

export const lockRetrospective = (retrospectiveId: string, locked: boolean, token?: string) =>
  api<Retrospective>(`/retrospectives/${retrospectiveId}/${locked ? 'lock' : 'unlock'}`, { method: 'POST' }, token);

export interface UpdateReviewStateRequest {
  active: boolean;
  filter: ReviewFilterType;
  filterParticipantId?: string | null;
  speakerParticipantId?: string | null;
  focusActive: boolean;
  focusEntryKey?: string | null;
}

export const updateReviewState = (
  retrospectiveId: string,
  request: UpdateReviewStateRequest,
  token?: string,
) => api<ReviewState>(`/retrospectives/${retrospectiveId}/review-state`, { method: 'PUT', body: JSON.stringify(request) }, token);

export const joinRetrospective = (retrospectiveId: string, request: JoinRetrospectiveRequest, token?: string) =>
  api<JoinRetrospectiveResponse>(
    `/retrospectives/${retrospectiveId}/join`,
    { method: 'POST', body: JSON.stringify(request) },
    token,
  );

export const generateInvitation = (retrospectiveId: string, token?: string) =>
  api<InvitationResponse>(`/retrospectives/${retrospectiveId}/invitation`, { method: 'POST' }, token);

export const revokeInvitation = (retrospectiveId: string, token?: string) =>
  api<boolean>(`/retrospectives/${retrospectiveId}/invitation`, { method: 'DELETE' }, token);

export const joinByInvitation = (invitationToken: string, request: JoinRetrospectiveRequest) =>
  api<JoinRetrospectiveResponse>(`/invitations/${encodeURIComponent(invitationToken)}/join`, {
    method: 'POST',
    body: JSON.stringify(request),
  });
