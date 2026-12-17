import { api, apiText } from './api';
import {
  ActionItem,
  ActionItemStatus,
  FeedbackCategory,
  FeedbackGroup,
  FeedbackItem,
  InvitationResponse,
  JoinRetrospectiveRequest,
  JoinRetrospectiveResponse,
  ReactionSummary,
  ReactionType,
  Retrospective,
  RetrospectiveDetail,
  RetrospectiveSummary,
  RetrospectiveTemplate,
  Team,
  Workspace,
  WorkspaceMember,
  WorkspacePlan,
  WorkspaceRole,
} from '../models/types';

export const listWorkspaces = () => api<Workspace[]>('/workspaces');

export const createWorkspace = (name: string) =>
  api<Workspace>('/workspaces', { method: 'POST', body: JSON.stringify({ name }) });

export const getWorkspaceMembers = (workspaceId: string) =>
  api<WorkspaceMember[]>(`/workspaces/${workspaceId}/members`);

export const addWorkspaceMember = (workspaceId: string, email: string, role: WorkspaceRole) =>
  api<WorkspaceMember>(`/workspaces/${workspaceId}/members`, {
    method: 'POST',
    body: JSON.stringify({ email, role }),
  });

export const removeWorkspaceMember = (workspaceId: string, memberId: string) =>
  api<boolean>(`/workspaces/${workspaceId}/members/${memberId}`, { method: 'DELETE' });

export const updateWorkspacePlan = (workspaceId: string, plan: WorkspacePlan) =>
  api<Workspace>(`/workspaces/${workspaceId}/plan`, { method: 'PUT', body: JSON.stringify({ plan }) });

export const listTeams = () => api<Team[]>('/teams');

export const getTeam = (teamId: string) => api<Team>(`/teams/${teamId}`);

export const createTeam = (workspaceId: string, name: string) =>
  api<Team>('/teams', { method: 'POST', body: JSON.stringify({ workspaceId, name }) });

export const updateTeam = (teamId: string, name: string) =>
  api<Team>(`/teams/${teamId}`, { method: 'PUT', body: JSON.stringify({ name }) });

export const deleteTeam = (teamId: string) => api<boolean>(`/teams/${teamId}`, { method: 'DELETE' });

export const listRetrospectives = (teamId: string) =>
  api<Retrospective[]>(`/teams/${teamId}/retrospectives`);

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

export const discussRetrospective = (retrospectiveId: string, token?: string) =>
  api<Retrospective>(`/retrospectives/${retrospectiveId}/discuss`, { method: 'POST' }, token);

export const completeRetrospective = (retrospectiveId: string, token?: string) =>
  api<Retrospective>(`/retrospectives/${retrospectiveId}/complete`, { method: 'POST' }, token);

export const lockRetrospective = (retrospectiveId: string, locked: boolean, token?: string) =>
  api<Retrospective>(`/retrospectives/${retrospectiveId}/${locked ? 'lock' : 'unlock'}`, { method: 'POST' }, token);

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

export const getSummary = (retrospectiveId: string, token?: string) =>
  api<RetrospectiveSummary>(`/retrospectives/${retrospectiveId}/summary`, {}, token);

export const downloadMarkdown = (retrospectiveId: string, token?: string) =>
  apiText(`/retrospectives/${retrospectiveId}/export/markdown`, token);

export const downloadCsv = (retrospectiveId: string, token?: string) =>
  apiText(`/retrospectives/${retrospectiveId}/export/csv`, token);
