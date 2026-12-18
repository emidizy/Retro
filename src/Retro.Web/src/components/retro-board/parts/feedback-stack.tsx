import { h } from '@stencil/core';
import type { FeedbackGroup, FeedbackItem } from '../../../models/feedback';
import { reactionMeta } from '../../../utils/format';

export interface FeedbackStackProps {
  group: FeedbackGroup;
  items: FeedbackItem[];
  expanded: boolean;
  busy: boolean;
  canManage: boolean;
  canFocus: boolean;
  speaking: boolean;
  menuOpen: boolean;
  editingTitle: boolean;
  editTitle: string;
  onToggleExpand: (group: FeedbackGroup) => void;
  onFocus: (group: FeedbackGroup) => void;
  onToggleMenu: (group: FeedbackGroup, event: Event) => void;
  onStartRename: (group: FeedbackGroup) => void;
  onCancelRename: () => void;
  onEditTitleChange: (value: string) => void;
  onSaveRename: (group: FeedbackGroup, event: Event) => void;
  onDissolve: (group: FeedbackGroup) => void;
  renderCard: (item: FeedbackItem) => any;
}

export function renderFeedbackStack({
  group,
  items,
  expanded,
  busy,
  canManage,
  canFocus,
  speaking,
  menuOpen,
  editingTitle,
  editTitle,
  onToggleExpand,
  onFocus,
  onToggleMenu,
  onStartRename,
  onCancelRename,
  onEditTitleChange,
  onSaveRename,
  onDissolve,
  renderCard,
}: FeedbackStackProps) {
  const topItem = items[0];
  const countLabel = `${items.length} card${items.length === 1 ? '' : 's'}`;
  const totalVotes = items.reduce((sum, item) => sum + item.voteCount, 0);
  const reactionTotals = reactionMeta
    .map((reaction) => ({
      ...reaction,
      count: items.reduce(
        (sum, item) =>
          sum + (item.reactionCounts.find((summary) => summary.reactionType === reaction.type)?.count ?? 0),
        0,
      ),
    }))
    .filter((reaction) => reaction.count > 0);
  const stackTitle = group.title?.trim() || null;

  return (
    <section
      class={{
        'feedback-stack': true,
        'feedback-stack--expanded': expanded,
        'feedback-stack--collapsed': !expanded,
        'feedback-stack--speaking': speaking,
      }}
      data-group-id={group.id}
      key={group.id}
    >
      <div class="feedback-stack__header">
        <button
          class="feedback-stack__toggle"
          type="button"
          aria-expanded={expanded}
          aria-label={`${expanded ? 'Collapse' : 'Expand'} ${countLabel}${stackTitle ? ` in ${stackTitle}` : ''}`}
          onClick={() => onToggleExpand(group)}
        >
          <span class="feedback-stack__chevron" aria-hidden="true">
            {expanded ? '▾' : '▸'}
          </span>
          {stackTitle ? <strong class="feedback-stack__title">{stackTitle}</strong> : null}
          <span class="feedback-stack__count">{countLabel}</span>
        </button>
        {canManage || canFocus ? (
          <div class="feedback-stack__tools">
            {canFocus ? (
              <button
                class="icon-btn"
                type="button"
                title="Focus this group"
                aria-label="Focus this group"
                disabled={busy}
                onClick={() => onFocus(group)}
              >
                <svg class="icon-btn__icon" viewBox="0 0 24 24" aria-hidden="true">
                  <circle cx="12" cy="12" r="7" />
                  <circle cx="12" cy="12" r="2" />
                  <path d="M12 2v3" />
                  <path d="M12 19v3" />
                  <path d="M2 12h3" />
                  <path d="M19 12h3" />
                </svg>
              </button>
            ) : null}
            {canManage ? (
              <button
                class="icon-btn icon-btn--compact feedback-stack__menu-button"
                type="button"
                title="Stack actions"
                aria-label="Stack actions"
                aria-expanded={menuOpen}
                aria-haspopup="menu"
                disabled={busy}
                onClick={(event) => onToggleMenu(group, event)}
              >
                ···
              </button>
            ) : null}
            {canManage && menuOpen ? (
              <div class="feedback-stack__menu" role="menu">
                <button
                  class="column-menu__item"
                  type="button"
                  role="menuitem"
                  onClick={() => onStartRename(group)}
                >
                  Rename
                </button>
                <button
                  class="column-menu__item column-menu__item--danger"
                  type="button"
                  role="menuitem"
                  onClick={() => onDissolve(group)}
                >
                  Dissolve stack
                </button>
              </div>
            ) : null}
          </div>
        ) : null}
      </div>

      {editingTitle ? (
        <form
          class="inline-form feedback-stack__rename"
          onSubmit={(event) => onSaveRename(group, event)}
        >
          <label class="visually-hidden" htmlFor={`stack-title-${group.id}`}>
            Topic title
          </label>
          <input
            class="input"
            id={`stack-title-${group.id}`}
            type="text"
            maxLength={200}
            placeholder="Topic title (optional)"
            value={editTitle}
            onInput={(event) => onEditTitleChange((event.target as HTMLInputElement).value)}
          />
          <button
            class="icon-btn"
            type="submit"
            title="Save topic title"
            aria-label="Save topic title"
            disabled={busy}
          >
            <svg class="icon-btn__icon" viewBox="0 0 24 24" aria-hidden="true">
              <path d="M5 13l4 4L19 7" />
            </svg>
          </button>
          <button
            class="icon-btn"
            type="button"
            title="Cancel rename"
            aria-label="Cancel rename"
            disabled={busy}
            onClick={onCancelRename}
          >
            <svg class="icon-btn__icon" viewBox="0 0 24 24" aria-hidden="true">
              <path d="M6 6l12 12" />
              <path d="M18 6L6 18" />
            </svg>
          </button>
        </form>
      ) : null}

      {!expanded && topItem ? (
        <div class="feedback-stack__deck" onClick={() => onToggleExpand(group)}>
          <span class="feedback-stack__layer feedback-stack__layer--2" aria-hidden="true" />
          <span class="feedback-stack__layer feedback-stack__layer--1" aria-hidden="true" />
          <article class="feedback-card feedback-card--stack-face">
            <p class="feedback-card__content">{topItem.content}</p>
            <div class="feedback-card__meta">
              <span>{topItem.authorDisplayName}</span>
              {topItem.isAnonymous ? <span class="feedback-card__anon">anonymous</span> : null}
              {topItem.isPrivate ? (
                <span class="feedback-card__private" title="Excluded from the summary">
                  Private
                </span>
              ) : null}
            </div>
            <div class="feedback-stack__summary">
              <span class="feedback-stack__metric" title="Total votes">
                ▲ {totalVotes}
              </span>
              {reactionTotals.map((reaction) => (
                <span class="feedback-stack__metric" title={reaction.label} key={reaction.type}>
                  <span aria-hidden="true">{reaction.emoji}</span> {reaction.count}
                </span>
              ))}
              {items.length > 1 ? (
                <span class="feedback-stack__more">+{items.length - 1} more</span>
              ) : null}
            </div>
          </article>
        </div>
      ) : (
        <div class="feedback-stack__cards">{items.map((item) => renderCard(item))}</div>
      )}
    </section>
  );
}
