import { Fragment, h } from '@stencil/core';
import type { ReactionType } from '../../../models/engagement';
import type { FeedbackItem } from '../../../models/feedback';
import type { RetrospectiveColumn, RetrospectiveDetail } from '../../../models/retrospectives';
import { reactionMeta } from '../../../utils/format';

export interface FeedbackCardProps {
  item: FeedbackItem;
  detail: RetrospectiveDetail;
  hasParticipant: boolean;
  isFacilitator: boolean;
  busy: boolean;
  columns: RetrospectiveColumn[];
  editing: boolean;
  editContent: string;
  editAnonymous: boolean;
  votesRemaining: number;
  canDrag: boolean;
  inStack: boolean;
  speaking: boolean;
  canFocus: boolean;
  menuOpen: boolean;
  onCardPointerDown: (item: FeedbackItem, event: PointerEvent) => void;
  onToggleMenu: (item: FeedbackItem, event: Event) => void;
  onRemoveFromStack: (item: FeedbackItem) => void;
  onFocus: (item: FeedbackItem) => void;
  onStartEdit: (item: FeedbackItem) => void;
  onCancelEdit: () => void;
  onEditContentChange: (value: string) => void;
  onEditAnonymousChange: (checked: boolean) => void;
  onSave: (item: FeedbackItem) => void;
  onDelete: (item: FeedbackItem) => void;
  onTogglePrivate: (item: FeedbackItem) => void;
  onChangeColumn: (item: FeedbackItem, columnId: string) => void;
  onGroupWith: (item: FeedbackItem, targetFeedbackId: string) => void;
  onToggleReaction: (item: FeedbackItem, reactionType: ReactionType) => void;
  onToggleVote: (item: FeedbackItem) => void;
}

export function renderFeedbackCard({
  item,
  detail,
  hasParticipant,
  isFacilitator,
  busy,
  columns,
  editing,
  editContent,
  editAnonymous,
  votesRemaining,
  canDrag,
  inStack,
  speaking,
  canFocus,
  menuOpen,
  onCardPointerDown,
  onToggleMenu,
  onRemoveFromStack,
  onFocus,
  onStartEdit,
  onCancelEdit,
  onEditContentChange,
  onEditAnonymousChange,
  onSave,
  onDelete,
  onTogglePrivate,
  onChangeColumn,
  onGroupWith,
  onToggleReaction,
  onToggleVote,
}: FeedbackCardProps) {
  const status = detail.status;
  const isDiscussion = status === 'Discussing';
  const isActive = status === 'Collecting' || status === 'Discussing';
  const canReact = hasParticipant && isDiscussion;
  const canVote = hasParticipant && isDiscussion;
  const canEditOwn = hasParticipant && isActive && item.isOwn;
  const canDelete = hasParticipant && isActive && (item.isOwn || isFacilitator);
  const canManageDiscussion = hasParticipant && isDiscussion;
  const columnTitle = (columnId: string) =>
    columns.find((column) => column.id === columnId)?.title ?? 'Unknown tab';
  const otherCards = isDiscussion ? detail.feedback.filter((other) => other.id !== item.id) : [];
  const cardLabel = (content: string) => (content.length > 52 ? `${content.slice(0, 52)}…` : content);

  return (
    <article
      class={{
        'feedback-card': true,
        'feedback-card--in-stack': inStack,
        'feedback-card--speaking': speaking,
        'feedback-card--draggable': canDrag && !editing,
      }}
      data-card-id={item.id}
      key={item.id}
      onPointerDown={canDrag && !editing ? (event) => onCardPointerDown(item, event) : undefined}
    >
      {editing ? (
        <div class="feedback-edit">
          <label class="visually-hidden" htmlFor={`edit-${item.id}`}>
            Edit feedback
          </label>
          <textarea
            class="textarea"
            id={`edit-${item.id}`}
            maxLength={2000}
            value={editContent}
            onInput={(event) => onEditContentChange((event.target as HTMLTextAreaElement).value)}
          />
          <label class="checkbox">
            <input
              type="checkbox"
              checked={editAnonymous}
              onChange={(event) => onEditAnonymousChange((event.target as HTMLInputElement).checked)}
            />
            <span>Anonymous</span>
          </label>
          <div class="feedback-edit__actions">
            <button class="btn btn--primary btn--small" type="button" disabled={busy} onClick={() => onSave(item)}>
              Save
            </button>
            <button class="btn btn--small" type="button" disabled={busy} onClick={onCancelEdit}>
              Cancel
            </button>
          </div>
        </div>
      ) : (
        <Fragment>
          <p class="feedback-card__content">{item.content}</p>
          <div class="feedback-card__meta">
            <span>{item.authorDisplayName}</span>
            {item.isAnonymous ? <span class="feedback-card__anon">anonymous</span> : null}
            {item.isPrivate ? (
              <span class="feedback-card__private" title="Excluded from the summary">
                Private
              </span>
            ) : null}
            {item.updatedAt ? <span class="muted">edited</span> : null}
          </div>
          <div class="feedback-card__social">
            <div class="reactions" role="group" aria-label="Reactions">
              {reactionMeta.map((reaction) => {
                const summary = item.reactionCounts.find((entry) => entry.reactionType === reaction.type);
                const count = summary?.count ?? 0;
                const reacted = summary?.reactedByMe ?? false;
                return (
                  <button
                    class={{ reaction: true, 'reaction--active': reacted }}
                    type="button"
                    title={reaction.label}
                    aria-label={`${reaction.label}${count ? ` (${count})` : ''}`}
                    aria-pressed={reacted}
                    disabled={!canReact || busy}
                    onClick={() => onToggleReaction(item, reaction.type)}
                  >
                    <span aria-hidden="true">{reaction.emoji}</span>
                    {count > 0 ? <span class="reaction__count">{count}</span> : null}
                  </button>
                );
              })}
            </div>

            <button
              class={{ 'vote-button': true, 'vote-button--active': item.hasVoted }}
              type="button"
              title={item.hasVoted ? 'Remove vote' : votesRemaining > 0 ? 'Vote for this feedback' : 'No votes remaining'}
              aria-label={item.hasVoted ? `Remove vote (${item.voteCount})` : `Vote (${item.voteCount})`}
              aria-pressed={item.hasVoted}
              disabled={!canVote || busy || (!item.hasVoted && votesRemaining <= 0)}
              onClick={() => onToggleVote(item)}
            >
              <span aria-hidden="true">▲</span>
              {item.voteCount}
            </button>
          </div>

          {hasParticipant && isActive ? (
            <div class="feedback-card__manage">
              <div class="feedback-card__buttons">
                {inStack && canManageDiscussion ? (
                  <button
                    class="icon-btn"
                    type="button"
                    title="Remove from stack"
                    aria-label="Remove from stack"
                    disabled={busy}
                    onClick={() => onRemoveFromStack(item)}
                  >
                    <svg class="icon-btn__icon" viewBox="0 0 24 24" aria-hidden="true">
                      <rect x="4" y="8" width="12" height="12" rx="2" />
                      <path d="M8 8V4h12v12h-4" />
                      <path d="M7 14h6" />
                    </svg>
                  </button>
                ) : null}
                {canEditOwn ? (
                  <button
                    class={{ 'icon-btn': true, 'icon-btn--active': item.isPrivate }}
                    type="button"
                    title={item.isPrivate ? 'Include in summary' : 'Mark private (exclude from summary)'}
                    aria-label={item.isPrivate ? 'Include in summary' : 'Mark feedback private'}
                    aria-pressed={item.isPrivate}
                    disabled={busy}
                    onClick={() => onTogglePrivate(item)}
                  >
                    <svg class="icon-btn__icon" viewBox="0 0 24 24" aria-hidden="true">
                      <rect x="5" y="11" width="14" height="10" rx="2" />
                      <path d="M8 11V7a4 4 0 0 1 8 0v4" />
                    </svg>
                  </button>
                ) : null}
                {canEditOwn ? (
                  <button
                    class="icon-btn"
                    type="button"
                    title="Edit feedback"
                    aria-label="Edit feedback"
                    disabled={busy}
                    onClick={() => onStartEdit(item)}
                  >
                    <svg class="icon-btn__icon" viewBox="0 0 24 24" aria-hidden="true">
                      <path d="M12 20h9" />
                      <path d="M16.5 3.5a2.12 2.12 0 0 1 3 3L7 19l-4 1 1-4Z" />
                    </svg>
                  </button>
                ) : null}
                {canDelete ? (
                  <button
                    class="icon-btn icon-btn--danger"
                    type="button"
                    title="Delete feedback"
                    aria-label="Delete feedback"
                    disabled={busy}
                    onClick={() => onDelete(item)}
                  >
                    <svg class="icon-btn__icon" viewBox="0 0 24 24" aria-hidden="true">
                      <path d="M3 6h18" />
                      <path d="M8 6V4h8v2" />
                      <path d="M19 6l-1 14H6L5 6" />
                      <path d="M10 11v6" />
                      <path d="M14 11v6" />
                    </svg>
                  </button>
                ) : null}
                {canFocus ? (
                  <button
                    class="icon-btn"
                    type="button"
                    title={item.groupId ? 'Focus this group' : 'Focus this card'}
                    aria-label={item.groupId ? 'Focus this group' : 'Focus this card'}
                    disabled={busy}
                    onClick={() => onFocus(item)}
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
                {canManageDiscussion ? (
                  <button
                    class={{ 'icon-btn': true, 'icon-btn--active': menuOpen, 'feedback-card__menu-button': true }}
                    type="button"
                    title="Card actions"
                    aria-label="Card actions"
                    aria-expanded={menuOpen}
                    aria-haspopup="menu"
                    disabled={busy}
                    onClick={(event) => onToggleMenu(item, event)}
                  >
                    ···
                  </button>
                ) : null}
              </div>
              {menuOpen && canManageDiscussion ? (
                <div class="feedback-card__menu" role="menu">
                  <div class="feedback-card__menu-field">
                    <label class="feedback-card__menu-label" htmlFor={`card-move-${item.id}`}>
                      Move to tab
                    </label>
                    <select
                      class="select select--compact"
                      id={`card-move-${item.id}`}
                      disabled={busy}
                      onChange={(event) => {
                        const columnId = (event.target as HTMLSelectElement).value;
                        if (columnId) {
                          onChangeColumn(item, columnId);
                        }
                      }}
                    >
                      {columns.map((column) => (
                        <option value={column.id} selected={item.columnId === column.id}>
                          {column.title}
                        </option>
                      ))}
                    </select>
                  </div>
                  {otherCards.length > 0 ? (
                    <div class="feedback-card__menu-field">
                      <label class="feedback-card__menu-label" htmlFor={`card-stack-${item.id}`}>
                        Stack with
                      </label>
                      <select
                        class="select select--compact"
                        id={`card-stack-${item.id}`}
                        disabled={busy}
                        onChange={(event) => {
                          const select = event.target as HTMLSelectElement;
                          const targetFeedbackId = select.value;
                          if (targetFeedbackId) {
                            onGroupWith(item, targetFeedbackId);
                            select.value = '';
                          }
                        }}
                      >
                        <option value="">Choose a card…</option>
                        {otherCards.map((other) => (
                          <option value={other.id}>
                            {cardLabel(other.content)} — {columnTitle(other.columnId)}
                          </option>
                        ))}
                      </select>
                    </div>
                  ) : null}
                </div>
              ) : null}
            </div>
          ) : null}
        </Fragment>
      )}
    </article>
  );
}
