import { Fragment, h } from '@stencil/core';
import type { ReactionType } from '../../../models/engagement';
import type { FeedbackItem } from '../../../models/feedback';
import type { RetrospectiveColumn, RetrospectiveDetail } from '../../../models/retrospectives';
import { reactionMeta } from '../../../utils/format';
import { groupTitle } from '../retro-board-state';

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
  onStartEdit: (item: FeedbackItem) => void;
  onCancelEdit: () => void;
  onEditContentChange: (value: string) => void;
  onEditAnonymousChange: (checked: boolean) => void;
  onSave: (item: FeedbackItem) => void;
  onDelete: (item: FeedbackItem) => void;
  onTogglePrivate: (item: FeedbackItem) => void;
  onChangeColumn: (item: FeedbackItem, columnId: string) => void;
  onChangeGroup: (item: FeedbackItem, groupId: string) => void;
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
  onStartEdit,
  onCancelEdit,
  onEditContentChange,
  onEditAnonymousChange,
  onSave,
  onDelete,
  onTogglePrivate,
  onChangeColumn,
  onChangeGroup,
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
  const currentGroupTitle = groupTitle(detail, item.groupId);

  return (
    <article class="feedback-card" key={item.id}>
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
          {currentGroupTitle ? <span class="group-tag">{currentGroupTitle}</span> : null}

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
              {isDiscussion ? (
                <div class="move-controls">
                  <select
                    class="select select--compact"
                    aria-label="Move feedback to tab"
                    disabled={busy}
                    onChange={(event) => onChangeColumn(item, (event.target as HTMLSelectElement).value)}
                  >
                    {columns.map((column) => (
                      <option value={column.id} selected={item.columnId === column.id}>
                        {column.title}
                      </option>
                    ))}
                  </select>
                  <select
                    class="select select--compact"
                    aria-label="Assign feedback to group"
                    disabled={busy}
                    onChange={(event) => onChangeGroup(item, (event.target as HTMLSelectElement).value)}
                  >
                    <option value="" selected={!item.groupId}>
                      No group
                    </option>
                    {detail.groups.map((group) => (
                      <option value={group.id} selected={item.groupId === group.id}>
                        {group.title}
                      </option>
                    ))}
                  </select>
                </div>
              ) : null}

              <div class="feedback-card__buttons">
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
              </div>
            </div>
          ) : null}
        </Fragment>
      )}
    </article>
  );
}
