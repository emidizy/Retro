import type { ActionItem } from './action-items';
import type { FeedbackGroup, FeedbackItem } from './feedback';

export type RetrospectiveStatus = 'Draft' | 'Collecting' | 'Discussing' | 'Completed';

export type RetrospectiveTemplate = 'Classic' | 'StartStopContinue' | 'FourLs';

export interface Retrospective {
  id: string;
  teamId: string;
  teamName: string;
  workspaceId: string;
  workspaceName: string;
  title: string;
  templateType: RetrospectiveTemplate;
  status: RetrospectiveStatus;
  facilitatorDisplayName: string;
  startsAt?: string | null;
  completedAt?: string | null;
  createdAt: string;
  updatedAt?: string | null;
  votesPerParticipant: number;
  isFeedbackLocked: boolean;
  participantCount: number;
  feedbackCount: number;
  invitationExpiresAt?: string | null;
  invitationIsActive: boolean;
}

export interface Participant {
  id: string;
  displayName: string;
  isAnonymous: boolean;
  isFacilitator: boolean;
  isCurrentParticipant: boolean;
  joinedAt: string;
  lastSeenAt: string;
}

export interface RetrospectiveDetail extends Retrospective {
  participants: Participant[];
  feedback: FeedbackItem[];
  groups: FeedbackGroup[];
  actionItems: ActionItem[];
  isFacilitator: boolean;
  currentParticipantId?: string | null;
  votesUsed: number;
  votesRemaining: number;
}

export interface JoinRetrospectiveRequest {
  displayName?: string;
  isAnonymous: boolean;
}

export interface JoinRetrospectiveResponse {
  token: string;
  participantId: string;
  retrospectiveId: string;
  displayName: string;
  isAnonymous: boolean;
  isFacilitator: boolean;
}

export interface InvitationResponse {
  token: string;
  expiresAt: string;
}

export interface RetroSession {
  token: string;
  participantId: string;
  retrospectiveId: string;
  displayName: string;
  isAnonymous: boolean;
  isFacilitator: boolean;
}
