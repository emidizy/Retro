import type { ReactionSummary } from './engagement';

export interface FeedbackItem {
  id: string;
  retrospectiveId: string;
  content: string;
  columnId: string;
  groupId?: string | null;
  isAnonymous: boolean;
  isPrivate: boolean;
  authorParticipantId?: string | null;
  authorDisplayName: string;
  createdAt: string;
  updatedAt?: string | null;
  voteCount: number;
  reactionCounts: ReactionSummary[];
  hasVoted: boolean;
  isOwn: boolean;
}

export interface FeedbackGroup {
  id: string;
  retrospectiveId: string;
  columnId: string;
  title?: string | null;
  createdAt: string;
  updatedAt?: string | null;
  feedbackCount: number;
}

export interface GroupWithFeedbackResponse {
  group: FeedbackGroup;
  movedFeedbackIds: string[];
}
