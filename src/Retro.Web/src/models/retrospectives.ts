import type { ActionItem } from './action-items';
import type { FeedbackGroup, FeedbackItem } from './feedback';
import type { WorkspacePlan } from './workspaces';

export type RetrospectiveStatus = 'Draft' | 'Collecting' | 'IceBreaker' | 'Discussing' | 'Completed';

export type RetrospectiveTemplate = 'Classic' | 'StartStopContinue' | 'FourLs';

export type ReviewFilterType = 'All' | 'Participant' | 'Anonymous';

export interface ReviewState {
  active: boolean;
  filter: ReviewFilterType;
  filterParticipantId?: string | null;
  speakerParticipantId?: string | null;
  focusActive: boolean;
  focusEntryKey?: string | null;
}

export interface IceBreakerState {
  topicIndex: number;
  topic?: string | null;
  turnOrder: string[];
  currentSpeakerParticipantId?: string | null;
}

export interface RetrospectiveColumn {
  id: string;
  title: string;
  position: number;
}

export interface Retrospective {
  id: string;
  teamId: string;
  teamName: string;
  workspaceId: string;
  workspaceName: string;
  workspacePlan: WorkspacePlan;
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

export interface RetrospectivePage {
  items: Retrospective[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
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
  columns: RetrospectiveColumn[];
  participants: Participant[];
  feedback: FeedbackItem[];
  groups: FeedbackGroup[];
  actionItems: ActionItem[];
  isFacilitator: boolean;
  currentParticipantId?: string | null;
  reviewState: ReviewState;
  iceBreaker: IceBreakerState;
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
  signedIn?: boolean;
}
