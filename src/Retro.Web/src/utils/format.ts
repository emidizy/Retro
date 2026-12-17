import type { ActionItemStatus } from '../models/action-items';
import type { ReactionType } from '../models/engagement';
import type { FeedbackCategory } from '../models/feedback';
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

export const categoryMeta: Record<FeedbackCategory, { label: string; short: string; className: string }> = {
  WentWell: { label: 'What went well', short: 'Went well', className: 'went-well' },
  DidNotGoWell: { label: "What didn't go well", short: "Didn't go well", className: 'did-not' },
  Improvement: { label: 'Ideas for improvement', short: 'Improvement', className: 'improve' },
  Start: { label: 'Start', short: 'Start', className: 'went-well' },
  Stop: { label: 'Stop', short: 'Stop', className: 'did-not' },
  Continue: { label: 'Continue', short: 'Continue', className: 'improve' },
  Liked: { label: 'Liked', short: 'Liked', className: 'went-well' },
  Learned: { label: 'Learned', short: 'Learned', className: 'improve' },
  Lacked: { label: 'Lacked', short: 'Lacked', className: 'did-not' },
  LongedFor: { label: 'Longed for', short: 'Longed for', className: 'improve' },
};

export function categoriesForTemplate(template: RetrospectiveTemplate): FeedbackCategory[] {
  switch (template) {
    case 'StartStopContinue':
      return ['Start', 'Stop', 'Continue'];
    case 'FourLs':
      return ['Liked', 'Learned', 'Lacked', 'LongedFor'];
    default:
      return ['WentWell', 'DidNotGoWell', 'Improvement'];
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
