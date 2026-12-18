import type { ActionItemStatus } from '../models/action-items';
import type { ReactionType } from '../models/engagement';
import type { RetrospectiveStatus, RetrospectiveTemplate } from '../models/retrospectives';
import { ApiError } from '../services/api';

export function describeError(error: unknown, fallback: string): string {
  if (error instanceof ApiError) {
    return error.message;
  }

  if (error instanceof Error && error.message) {
    return error.message;
  }

  return fallback;
}

export type ColumnAccent = 'went-well' | 'did-not' | 'improve' | 'warm';

export function columnAccent(title: string): ColumnAccent {
  switch (title.trim().toLowerCase()) {
    case 'what went well':
    case 'start':
    case 'liked':
      return 'went-well';
    case "what didn't go well":
    case 'stop':
    case 'lacked':
      return 'did-not';
    case 'ideas for improvement':
    case 'continue':
    case 'learned':
      return 'improve';
    default:
      return 'warm';
  }
}

export const reactionMeta: { type: ReactionType; emoji: string; label: string }[] = [
  { type: 'ThumbsUp', emoji: '👍', label: 'Thumbs up' },
  { type: 'Heart', emoji: '❤️', label: 'Heart' },
  { type: 'Eyes', emoji: '👀', label: 'Eyes' },
  { type: 'PartyPopper', emoji: '🎉', label: 'Celebrate' },
];

export function statusLabel(status: RetrospectiveStatus): string {
  switch (status) {
    case 'Draft':
      return 'Draft';
    case 'Collecting':
      return 'Collecting';
    case 'IceBreaker':
      return 'Ice breaker';
    case 'Discussing':
      return 'Discussing';
    case 'Completed':
      return 'Completed';
  }
}

export function statusClass(status: RetrospectiveStatus): string {
  return `status status--${status.toLowerCase()}`;
}

export function templateLabel(template: RetrospectiveTemplate): string {
  switch (template) {
    case 'Classic':
      return 'Classic';
    case 'StartStopContinue':
      return 'Start / Stop / Continue';
    case 'FourLs':
      return 'Four Ls';
  }
}

export function actionStatusLabel(status: ActionItemStatus): string {
  switch (status) {
    case 'Open':
      return 'Open';
    case 'InProgress':
      return 'In progress';
    case 'Completed':
      return 'Completed';
  }
}

export function formatDateTime(value?: string | null): string {
  if (!value) {
    return '';
  }

  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return '';
  }

  return date.toLocaleString(undefined, {
    year: 'numeric',
    month: 'short',
    day: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  });
}

export function formatDate(value?: string | null): string {
  if (!value) {
    return '';
  }

  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return '';
  }

  return date.toLocaleDateString(undefined, {
    year: 'numeric',
    month: 'short',
    day: 'numeric',
  });
}

export function initials(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) {
    return '?';
  }

  if (parts.length === 1) {
    return parts[0].slice(0, 2).toUpperCase();
  }

  return `${parts[0][0]}${parts[parts.length - 1][0]}`.toUpperCase();
}
