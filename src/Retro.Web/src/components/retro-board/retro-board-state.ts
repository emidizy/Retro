import type { ActionItem } from '../../models/action-items';
import type { ReactionSummary } from '../../models/engagement';
import type { FeedbackGroup, FeedbackItem } from '../../models/feedback';
import type {
  IceBreakerState,
  Participant,
  RetrospectiveColumn,
  RetrospectiveDetail,
  ReviewFilterType,
  ReviewState,
} from '../../models/retrospectives';

export interface BoardRealtimeState {
  detail: RetrospectiveDetail;
  ownFeedbackIds: Set<string>;
  currentParticipantId: string | null;
}

export interface FeedbackUpsertResult {
  detail: RetrospectiveDetail;
  ownFeedbackIds: Set<string>;
}

export function applyRealtimeEvent(state: BoardRealtimeState, event: string, payload: any): BoardRealtimeState {
  const detail = state.detail;

  switch (event) {
    case 'ParticipantJoined': {
      const participant = payload as Participant;
      const exists = detail.participants.some((item) => item.id === participant.id);
      return {
        ...state,
        detail: {
          ...detail,
          participants: exists
            ? detail.participants.map((item) => (item.id === participant.id ? participant : item))
            : [...detail.participants, participant],
        },
      };
    }
    case 'ParticipantLeft':
      return {
        ...state,
        detail: {
          ...detail,
          participants: detail.participants.filter((item) => item.id !== payload.id),
        },
      };
    case 'ColumnCreated':
    case 'ColumnUpdated': {
      const incoming = payload as RetrospectiveColumn;
      const exists = detail.columns.some((column) => column.id === incoming.id);
      return {
        ...state,
        detail: {
          ...detail,
          columns: orderedColumns(
            exists
              ? detail.columns.map((column) => (column.id === incoming.id ? incoming : column))
              : [...detail.columns, incoming],
          ),
        },
      };
    }
    case 'ColumnDeleted':
      return {
        ...state,
        detail: {
          ...detail,
          columns: detail.columns.filter((column) => column.id !== payload.columnId),
          groups: detail.groups.filter((group) => group.columnId !== payload.columnId),
          feedback: detail.feedback.filter((item) => item.columnId !== payload.columnId),
        },
      };
    case 'ColumnsReordered':
      return Array.isArray(payload)
        ? { ...state, detail: { ...detail, columns: orderedColumns(payload as RetrospectiveColumn[]) } }
        : state;
    case 'FeedbackCreated':
    case 'FeedbackUpdated':
    case 'FeedbackMoved': {
      const updated = applyFeedbackUpsert(detail, state.ownFeedbackIds, payload as FeedbackItem);
      return { ...state, detail: updated.detail, ownFeedbackIds: updated.ownFeedbackIds };
    }
    case 'FeedbackDeleted': {
      const ownFeedbackIds = new Set(state.ownFeedbackIds);
      ownFeedbackIds.delete(payload.feedbackItemId);
      return {
        ...state,
        ownFeedbackIds,
        detail: {
          ...detail,
          feedback: detail.feedback.filter((item) => item.id !== payload.feedbackItemId),
        },
      };
    }
    case 'FeedbackGroupCreated':
      return detail.groups.some((group) => group.id === payload.id)
        ? state
        : { ...state, detail: { ...detail, groups: [...detail.groups, payload as FeedbackGroup] } };
    case 'FeedbackGroupUpdated':
      return {
        ...state,
        detail: {
          ...detail,
          groups: detail.groups.map((group) => (group.id === payload.id ? (payload as FeedbackGroup) : group)),
        },
      };
    case 'FeedbackGroupDeleted':
      return {
        ...state,
        detail: {
          ...detail,
          groups: detail.groups.filter((group) => group.id !== payload.feedbackGroupId),
          feedback: detail.feedback.map((item) =>
            item.groupId === payload.feedbackGroupId ? { ...item, groupId: null } : item,
          ),
        },
      };
    case 'ReactionAdded':
    case 'ReactionRemoved':
      return {
        ...state,
        detail: applyReactionEvent(detail, payload, event === 'ReactionAdded', state.currentParticipantId),
      };
    case 'VoteAdded':
    case 'VoteRemoved':
      return {
        ...state,
        detail: applyVoteEvent(detail, payload, event === 'VoteAdded', state.currentParticipantId),
      };
    case 'ActionItemCreated':
    case 'ActionItemUpdated':
      return { ...state, detail: upsertActionItem(detail, payload as ActionItem) };
    case 'ActionItemDeleted':
      return {
        ...state,
        detail: {
          ...detail,
          actionItems: detail.actionItems.filter((action) => action.id !== payload.actionItemId),
        },
      };
    case 'ReviewStateChanged':
      return {
        ...state,
        detail: { ...detail, reviewState: normalizeReviewState(payload as ReviewState) },
      };
    case 'IceBreakerStateChanged':
      return {
        ...state,
        detail: { ...detail, iceBreaker: normalizeIceBreakerState(payload as IceBreakerState) },
      };
    case 'RetrospectiveStatusChanged':
      return {
        ...state,
        detail: {
          ...detail,
          status: payload.status,
          isFeedbackLocked: payload.isFeedbackLocked,
          startsAt: payload.startsAt ?? detail.startsAt,
          completedAt: payload.completedAt ?? detail.completedAt,
          iceBreaker: payload.iceBreaker
            ? normalizeIceBreakerState(payload.iceBreaker as IceBreakerState)
            : detail.iceBreaker,
          reviewState: payload.status === 'Discussing' ? normalizeReviewState(detail.reviewState) : inactiveReviewState(),
        },
      };
    default:
      return state;
  }
}

export function applyFeedbackUpsert(
  detail: RetrospectiveDetail,
  ownFeedbackIds: Set<string>,
  incoming: FeedbackItem,
): FeedbackUpsertResult {
  const existing = detail.feedback.find((item) => item.id === incoming.id);
  const isOwn = incoming.isOwn || ownFeedbackIds.has(incoming.id);
  const merged = existing ? mergeFeedbackUpdate(existing, incoming, isOwn) : { ...incoming, isOwn };

  return {
    ownFeedbackIds: new Set(ownFeedbackIds),
    detail: {
      ...detail,
      feedback: existing
        ? detail.feedback.map((item) => (item.id === incoming.id ? merged : item))
        : [...detail.feedback, merged],
    },
  };
}

export function upsertActionItem(detail: RetrospectiveDetail, action: ActionItem): RetrospectiveDetail {
  const exists = detail.actionItems.some((item) => item.id === action.id);
  return {
    ...detail,
    actionItems: exists
      ? detail.actionItems.map((item) => (item.id === action.id ? action : item))
      : [...detail.actionItems, action],
  };
}

export function orderedColumns(columns: RetrospectiveColumn[]): RetrospectiveColumn[] {
  return [...columns].sort((a, b) => a.position - b.position);
}

export function feedbackForColumn(detail: RetrospectiveDetail, columnId: string): FeedbackItem[] {
  const items = detail.feedback.filter((item) => item.columnId === columnId);
  if (detail.status === 'Discussing') {
    return [...items].sort((a, b) => b.voteCount - a.voteCount || a.createdAt.localeCompare(b.createdAt));
  }

  return [...items].sort((a, b) => a.createdAt.localeCompare(b.createdAt));
}

export interface FeedbackStackEntry {
  group: FeedbackGroup;
  items: FeedbackItem[];
}

export type ColumnBoardEntry =
  | { type: 'stack'; group: FeedbackGroup; items: FeedbackItem[] }
  | { type: 'card'; item: FeedbackItem };

export function columnBoardEntries(detail: RetrospectiveDetail, columnId: string): ColumnBoardEntry[] {
  const items = feedbackForColumn(detail, columnId);
  const groupsById = new Map(
    detail.groups
      .filter((group) => group.columnId === columnId)
      .map((group) => [group.id, group] as const),
  );
  const seen = new Set<string>();
  const entries: ColumnBoardEntry[] = [];

  for (const item of items) {
    const group = item.groupId ? groupsById.get(item.groupId) : undefined;
    if (!group) {
      entries.push({ type: 'card', item });
      continue;
    }

    if (seen.has(group.id)) {
      continue;
    }

    seen.add(group.id);
    const groupItems = items
      .filter((entry) => entry.groupId === group.id)
      .sort((a, b) => b.voteCount - a.voteCount || a.createdAt.localeCompare(b.createdAt));
    entries.push({ type: 'stack', group, items: groupItems });
  }

  return entries;
}

export function groupTitle(detail: RetrospectiveDetail, groupId?: string | null): string | null {
  if (!groupId) {
    return null;
  }

  return detail.groups.find((group) => group.id === groupId)?.title ?? null;
}

export function groupCount(detail: RetrospectiveDetail, groupId: string): number {
  return detail.feedback.filter((item) => item.groupId === groupId).length;
}

export function remainingVotes(detail: RetrospectiveDetail): number {
  const votesUsed = detail.feedback.filter((item) => item.hasVoted).length;
  return Math.max(0, detail.votesPerParticipant - votesUsed);
}

export function inactiveReviewState(): ReviewState {
  return {
    active: false,
    filter: 'All',
    filterParticipantId: null,
    speakerParticipantId: null,
    focusActive: false,
    focusEntryKey: null,
  };
}

export function normalizeIceBreakerState(state?: IceBreakerState | null): IceBreakerState {
  return {
    topicIndex: state?.topicIndex ?? 0,
    topic: state?.topic ?? null,
    turnOrder: Array.isArray(state?.turnOrder) ? state.turnOrder : [],
    currentSpeakerParticipantId: state?.currentSpeakerParticipantId ?? null,
  };
}

export function normalizeReviewState(state?: ReviewState | null): ReviewState {
  if (!state?.active) {
    return inactiveReviewState();
  }

  const filter: ReviewFilterType =
    state.filter === 'Participant' || state.filter === 'Anonymous' ? state.filter : 'All';

  return {
    active: true,
    filter,
    filterParticipantId: filter === 'Participant' ? state.filterParticipantId ?? null : null,
    speakerParticipantId: state.speakerParticipantId ?? null,
    focusActive: !!state.focusActive,
    focusEntryKey: state.focusActive ? state.focusEntryKey ?? null : null,
  };
}

export function reviewVisibleFeedback(detail: RetrospectiveDetail, state?: ReviewState | null): FeedbackItem[] {
  const normalized = normalizeReviewState(state);
  if (!normalized.active || normalized.filter === 'All') {
    return detail.feedback;
  }

  if (normalized.filter === 'Anonymous') {
    return detail.feedback.filter((item) => item.isAnonymous);
  }

  if (normalized.filter === 'Participant' && normalized.filterParticipantId) {
    return detail.feedback.filter(
      (item) => !item.isAnonymous && item.authorParticipantId === normalized.filterParticipantId,
    );
  }

  return detail.feedback;
}

export function applyReviewFilter(detail: RetrospectiveDetail): RetrospectiveDetail {
  const state = normalizeReviewState(detail.reviewState);
  if (detail.status !== 'Discussing' || !state.active || state.filter === 'All') {
    return detail;
  }

  return { ...detail, feedback: reviewVisibleFeedback(detail, state) };
}

export function reviewFilterParticipants(
  detail: RetrospectiveDetail,
  selectedParticipantId?: string | null,
): Participant[] {
  const authorIds = new Set(
    detail.feedback
      .filter((item) => !item.isAnonymous && item.authorParticipantId)
      .map((item) => item.authorParticipantId!),
  );

  return detail.participants.filter(
    (participant) =>
      !participant.isAnonymous &&
      (authorIds.has(participant.id) || (!!selectedParticipantId && participant.id === selectedParticipantId)),
  );
}

export function reviewAnonymousCount(detail: RetrospectiveDetail): number {
  return detail.feedback.filter((item) => item.isAnonymous).length;
}

export function reviewSpeakerCandidates(
  detail: RetrospectiveDetail,
  state?: ReviewState | null,
): Participant[] {
  const visible = reviewVisibleFeedback(detail, state);
  const authorIds = new Set(
    visible
      .filter((item) => !item.isAnonymous && item.authorParticipantId)
      .map((item) => item.authorParticipantId!),
  );

  return detail.participants.filter(
    (participant) => !participant.isAnonymous && authorIds.has(participant.id),
  );
}

export function reviewItemIsSpeaking(item: FeedbackItem, state?: ReviewState | null): boolean {
  const normalized = normalizeReviewState(state);
  return (
    normalized.active &&
    !!normalized.speakerParticipantId &&
    !item.isAnonymous &&
    item.authorParticipantId === normalized.speakerParticipantId
  );
}

export type FocusSlide =
  | { key: string; type: 'stack'; column: RetrospectiveColumn; group: FeedbackGroup; items: FeedbackItem[] }
  | { key: string; type: 'card'; column: RetrospectiveColumn; item: FeedbackItem };

export function focusQueue(detail: RetrospectiveDetail): FocusSlide[] {
  const reviewState = normalizeReviewState(detail.reviewState);
  const boardDetail = applyReviewFilter({ ...detail, reviewState });
  const queue: FocusSlide[] = [];

  for (const column of orderedColumns(detail.columns)) {
    for (const entry of columnBoardEntries(boardDetail, column.id)) {
      if (entry.type === 'stack') {
        queue.push({
          key: `group:${entry.group.id}`,
          type: 'stack',
          column,
          group: entry.group,
          items: entry.items,
        });
      } else {
        queue.push({ key: `card:${entry.item.id}`, type: 'card', column, item: entry.item });
      }
    }
  }

  return queue;
}

export function focusSlideItems(slide: FocusSlide): FeedbackItem[] {
  return slide.type === 'stack' ? slide.items : [slide.item];
}

export function focusSlideOwners(detail: RetrospectiveDetail, slide: FocusSlide): Participant[] {
  const ownerIds: string[] = [];
  for (const item of focusSlideItems(slide)) {
    if (!item.isAnonymous && item.authorParticipantId && !ownerIds.includes(item.authorParticipantId)) {
      ownerIds.push(item.authorParticipantId);
    }
  }

  const participantsById = new Map(detail.participants.map((participant) => [participant.id, participant]));
  return ownerIds
    .map((id) => participantsById.get(id))
    .filter((participant): participant is Participant => !!participant && !participant.isAnonymous);
}

export function focusSlideHasAnonymous(slide: FocusSlide): boolean {
  return focusSlideItems(slide).some((item) => item.isAnonymous);
}

function applyReactionEvent(
  detail: RetrospectiveDetail,
  payload: any,
  added: boolean,
  currentParticipantId: string | null,
): RetrospectiveDetail {
  if (!payload) {
    return detail;
  }

  const isSelf = payload.participantId === currentParticipantId;
  return {
    ...detail,
    feedback: detail.feedback.map((item) => {
      if (item.id !== payload.feedbackItemId) {
        return item;
      }

      const existing = item.reactionCounts.find((summary) => summary.reactionType === payload.reactionType);
      const reactedByMe = isSelf ? added : existing?.reactedByMe ?? false;
      const next: ReactionSummary = {
        reactionType: payload.reactionType,
        count: payload.count,
        reactedByMe,
      };
      const others = item.reactionCounts.filter((summary) => summary.reactionType !== payload.reactionType);
      return { ...item, reactionCounts: [...others, next] };
    }),
  };
}

function applyVoteEvent(
  detail: RetrospectiveDetail,
  payload: any,
  added: boolean,
  currentParticipantId: string | null,
): RetrospectiveDetail {
  if (!payload) {
    return detail;
  }

  const isSelf = payload.participantId === currentParticipantId;
  return {
    ...detail,
    feedback: detail.feedback.map((item) =>
      item.id === payload.feedbackItemId
        ? { ...item, voteCount: payload.voteCount, hasVoted: isSelf ? added : item.hasVoted }
        : item,
    ),
  };
}

function mergeFeedbackUpdate(existing: FeedbackItem, incoming: FeedbackItem, isOwn: boolean): FeedbackItem {
  const reactedLookup = new Map(
    existing.reactionCounts.map((summary) => [summary.reactionType, summary.reactedByMe]),
  );
  const reactionCounts = incoming.reactionCounts.map((summary) => ({
    ...summary,
    reactedByMe: reactedLookup.get(summary.reactionType) ?? summary.reactedByMe,
  }));

  return {
    ...incoming,
    isOwn,
    hasVoted: existing.hasVoted,
    reactionCounts,
  };
}
