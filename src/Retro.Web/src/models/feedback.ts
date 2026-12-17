import type { ReactionSummary } from './engagement';

export type FeedbackCategory =
  | 'WentWell'
  | 'DidNotGoWell'
  | 'Improvement'
  | 'Start'
  | 'Stop'
  | 'Continue'
  | 'Liked'
  | 'Learned'
  | 'Lacked'
  | 'LongedFor';

export interface FeedbackItem {
  id: string;
  retrospectiveId: string;
  content: string;
  category: FeedbackCategory;
  groupId?: string | null;
  isAnonymous: boolean;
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
  title: string;
  createdAt: string;
  updatedAt?: string | null;
  feedbackCount: number;
}
