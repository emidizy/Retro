import type { ActionItem } from './action-items';
import type { RetrospectiveTemplate } from './retrospectives';

export interface FeedbackSummaryItem {
  id: string;
  content: string;
  columnId: string;
  groupTitle?: string | null;
  voteCount: number;
  reactionCount: number;
  authorDisplayName: string;
  isAnonymous: boolean;
  createdAt: string;
}

export interface FeedbackGroupSummary {
  id: string;
  title?: string | null;
  items: FeedbackSummaryItem[];
}

export interface DiscussionHighlights {
  mostVoted: FeedbackSummaryItem[];
  mostReacted: FeedbackSummaryItem[];
  groups: FeedbackGroupSummary[];
}

export interface SummaryStatistics {
  totalFeedbackItems: number;
  totalVotes: number;
  totalReactions: number;
  groupCount: number;
  actionItemCount: number;
  participantCount: number;
}

export interface SummaryCategory {
  columnId: string;
  title: string;
  position: number;
  items: FeedbackSummaryItem[];
}

export interface SummaryShareTeam {
  id: string;
  name: string;
  isShared: boolean;
}

export interface SummaryShareOptions {
  workspaceId: string;
  allowsSummarySharing: boolean;
  canManageShares: boolean;
  teams: SummaryShareTeam[];
}

export interface ShareSummaryRequest {
  allTeams: boolean;
  teamIds: string[];
}

export interface RetrospectiveSummary {
  session: {
    teamName: string;
    title: string;
    date: string;
    participantCount: number;
  };
  templateType: RetrospectiveTemplate;
  canViewBoard: boolean;
  categories: SummaryCategory[];
  discussionHighlights: DiscussionHighlights;
  actionItems: ActionItem[];
  statistics: SummaryStatistics;
}
