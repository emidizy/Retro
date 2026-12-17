import { h } from '@stencil/core';
import type { FeedbackCategory } from '../../../models/feedback';
import type { RetrospectiveDetail } from '../../../models/retrospectives';
import { categoryMeta } from '../../../utils/format';

export interface FeedbackComposerProps {
  detail: RetrospectiveDetail;
  hasParticipant: boolean;
  busy: boolean;
  categories: FeedbackCategory[];
  category: FeedbackCategory;
  content: string;
  anonymous: boolean;
  onCategoryChange: (category: FeedbackCategory) => void;
  onContentChange: (value: string) => void;
  onAnonymousChange: (checked: boolean) => void;
  onSubmit: (event: Event) => void;
  onViewSummary: () => void;
}

export function renderFeedbackComposer({
  detail,
  hasParticipant,
  busy,
  categories,
  category,
  content,
  anonymous,
  onCategoryChange,
  onContentChange,
  onAnonymousChange,
  onSubmit,
  onViewSummary,
}: FeedbackComposerProps) {
  const status = detail.status;
  const isCompleted = status === 'Completed';
  const canSubmit = hasParticipant && (status === 'Collecting' || status === 'Discussing') && !detail.isFeedbackLocked;

  if (isCompleted) {
    return (
      <div class="board-banner">
        <div>
          <strong>This retrospective is complete.</strong>
          <p class="muted">The board is read-only. View the summary when you are ready to share it.</p>
        </div>
        <button class="btn btn--primary" type="button" onClick={onViewSummary}>
          View summary
        </button>
      </div>
    );
  }

  if (status === 'Draft') {
    return (
      <div class="notice">
        This session is still a draft. {detail.isFacilitator ? 'Start the session when your team is ready.' : 'The facilitator needs to start the session before feedback can be added.'}
      </div>
    );
  }

  if (detail.isFeedbackLocked) {
    return <div class="notice">Feedback submissions are locked by the facilitator.</div>;
  }

  if (!canSubmit) {
    return <div class="notice">Join as a participant to post feedback, react and vote.</div>;
  }

  return (
    <form class="composer" onSubmit={onSubmit}>
      <div class="composer__categories" role="group" aria-label="Feedback category">
        {categories.map((entry) => (
          <button
            class={{
              'category-tab': true,
              [`category-tab--${categoryMeta[entry].className}`]: true,
              'category-tab--active': category === entry,
            }}
            type="button"
            aria-pressed={category === entry}
            onClick={() => onCategoryChange(entry)}
          >
            {categoryMeta[entry].label}
          </button>
        ))}
      </div>
      <label class="visually-hidden" htmlFor="new-feedback">
        Feedback
      </label>
      <textarea
        class="textarea composer__input"
        id="new-feedback"
        maxLength={2000}
        placeholder="Share an observation, a win, a friction point or an idea…"
        value={content}
        onInput={(event) => onContentChange((event.target as HTMLTextAreaElement).value)}
      />
      <div class="composer__row">
        <label class="checkbox">
          <input
            type="checkbox"
            checked={anonymous}
            onChange={(event) => onAnonymousChange((event.target as HTMLInputElement).checked)}
          />
          <span>Post anonymously</span>
        </label>
        <button class="btn btn--primary" type="submit" disabled={busy || !content.trim()}>
          Post feedback
        </button>
      </div>
    </form>
  );
}
