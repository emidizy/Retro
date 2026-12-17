export interface UserProfile {
  id: string;
  email: string;
  displayName: string;
  profileImageUrl?: string | null;
}

export interface AuthResponse {
  token: string;
  user: UserProfile;
}

export interface AuthConfig {
  googleClientId?: string | null;
  devLoginEnabled: boolean;
}

export type WorkspacePlan = 'Free' | 'Pro';
export type WorkspaceRole = 'Owner' | 'Admin' | 'Member';

export interface Workspace {
  id: string;
  name: string;
  ownerUserId: string;
  plan: WorkspacePlan;
  role: WorkspaceRole;
  memberCount: number;
  teamCount: number;
  createdAt: string;
}

export interface WorkspaceMember {
  id: string;
  userId: string;
  email: string;
  displayName: string;
  role: WorkspaceRole;
  joinedAt: string;
}

export interface Team {
  id: string;
  workspaceId: string;
  workspaceName: string;
  workspacePlan: WorkspacePlan;
  name: string;
  createdAt: string;
}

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
  createdByUserId: string;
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

export type FeedbackCategory = 'WentWell' | 'DidNotGoWell' | 'Improvement';
export type ReactionType = 'ThumbsUp' | 'Heart' | 'Eyes' | 'PartyPopper';
export type ActionItemStatus = 'Open' | 'InProgress' | 'Completed';

export interface ReactionSummary {
  reactionType: ReactionType;
  count: number;
  reactedByMe: boolean;
}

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

export interface ActionItem {
  id: string;
  retrospectiveId: string;
  feedbackItemId?: string | null;
  description: string;
  assignedToParticipantId?: string | null;
  assignedToDisplayName?: string | null;
  dueDate?: string | null;
  status: ActionItemStatus;
  createdAt: string;
  updatedAt?: string | null;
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
