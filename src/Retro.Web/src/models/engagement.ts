export type ReactionType = 'ThumbsUp' | 'Heart' | 'Eyes' | 'PartyPopper';

export interface ReactionSummary {
  reactionType: ReactionType;
  count: number;
  reactedByMe: boolean;
}
