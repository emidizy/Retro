import type { ActionItem } from './action-items';
import type { FeedbackCategory } from './feedback';

export interface FeedbackSummaryItem {
  id: string;
  content: string;
  category: FeedbackCategory;
  groupTitle?: string | null;
  voteCount: number;
  reactionCount: number;
  authorDisplayName: string;
  isAnonymous: boolean;
  createdAt: string;
}

export interface FeedbackGroupSummary {
  id: string;
  title: string;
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

export interface RetrospectiveSummary {
  session: {
    teamName: string;
    title: string;
    date: string;
    participantCount: number;
  };
  whatWentWell: FeedbackSummaryItem[];
  challenges: FeedbackSummaryItem[];
  improvementOpportunities: FeedbackSummaryItem[];
  discussionHighlights: DiscussionHighlights;
  actionItems: ActionItem[];
  statistics: SummaryStatistics;
}
