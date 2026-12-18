import { h } from '@stencil/core';
import type { ReactionType } from '../../../models/engagement';
import type { FeedbackGroup, FeedbackItem } from '../../../models/feedback';
import type { Participant } from '../../../models/retrospectives';
import type { FocusSlide } from '../retro-board-state';
import { columnAccent, initials, reactionMeta } from '../../../utils/format';

export interface FocusStageProps {
  isFacilitator: boolean;
  busy: boolean;
  canReact: boolean;
  canEditGroupTitle: boolean;
  editingGroupTitle: boolean;
  editGroupTitle: string;
  slide: FocusSlide | null;
  index: number;
  total: number;
  owners: Participant[];
  hasAnonymous: boolean;
  speakerParticipantId?: string | null;
  onToggleReaction: (item: FeedbackItem, reactionType: ReactionType) => void;
  onStartGroupTitleEdit: (group: FeedbackGroup) => void;
  onCancelGroupTitleEdit: () => void;
  onGroupTitleChange: (value: string) => void;
  onSaveGroupTitle: (group: FeedbackGroup, event: Event) => void;
  onExit: () => void;
  onPrev: () => void;
  onNext: () => void;
  onNextOwner: () => void;
  onSelectOwner: (participantId: string) => void;
}

function renderFocusCard(
  item: FeedbackItem,
  speakerParticipantId: string | null | undefined,
  canReact: boolean,
  busy: boolean,
  onToggleReaction: (item: FeedbackItem, reactionType: ReactionType) => void,
) {
  const speaking =
    !item.isAnonymous && !!speakerParticipantId && item.authorParticipantId === speakerParticipantId;

  return (
    <article
      class={{ 'focus-card': true, 'focus-card--speaking': speaking }}
      key={item.id}
    >
      <p class="focus-card__content">{item.content}</p>
      <div class="focus-card__meta">
        <span class="focus-card__author">{item.authorDisplayName}</span>
        {item.isAnonymous ? <span class="feedback-card__anon">anonymous</span> : null}
        {item.isPrivate ? (
          <span class="feedback-card__private" title="Excluded from the summary">
            Private
          </span>
        ) : null}
        <span class="focus-card__votes" title="Votes">
          ▲ {item.voteCount}
        </span>
      </div>
      <div class="focus-card__reactions">
        <span class="focus-card__reaction-label">React</span>
        <div class="reactions" role="group" aria-label="Reactions">
          {reactionMeta.map((reaction) => {
            const summary = item.reactionCounts.find(
              (entry) => entry.reactionType === reaction.type,
            );
            const count = summary?.count ?? 0;
            const reacted = summary?.reactedByMe ?? false;
            return (
              <button
                class={{ reaction: true, 'reaction--active': reacted }}
                type="button"
                key={reaction.type}
                title={reaction.label}
                aria-label={`${reaction.label}${count ? ` (${count})` : ''}`}
                aria-pressed={reacted ? 'true' : 'false'}
                disabled={!canReact || busy}
                onClick={() => onToggleReaction(item, reaction.type)}
              >
                <span aria-hidden="true">{reaction.emoji}</span>
                {count > 0 ? <span class="reaction__count">{count}</span> : null}
              </button>
            );
          })}
        </div>
      </div>
    </article>
  );
}

export function renderFocusStage({
  isFacilitator,
  busy,
  canReact,
  canEditGroupTitle,
  editingGroupTitle,
  editGroupTitle,
  slide,
  index,
  total,
  owners,
  hasAnonymous,
  speakerParticipantId,
  onToggleReaction,
  onStartGroupTitleEdit,
  onCancelGroupTitleEdit,
  onGroupTitleChange,
  onSaveGroupTitle,
  onExit,
  onPrev,
  onNext,
  onNextOwner,
  onSelectOwner,
}: FocusStageProps) {
  if (!slide) {
    return (
      <div class="focus-overlay no-print">
        <section
          class="focus-stage focus-stage--empty"
          role="dialog"
          aria-modal="true"
          aria-label="Focus walkthrough"
          tabIndex={-1}
        >
          <header class="focus-stage__head">
            <div>
              <span class="eyebrow">Focus walkthrough</span>
              <p class="muted">No cards match the current filter.</p>
            </div>
            {isFacilitator ? (
              <button class="btn btn--small btn--ghost" type="button" disabled={busy} onClick={onExit}>
                Exit focus
              </button>
            ) : (
              <span class="muted focus-stage__following">Following presenter</span>
            )}
          </header>
        </section>
      </div>
    );
  }

  const accent = columnAccent(slide.column.title);
  const groupTitle = slide.type === 'stack' ? slide.group.title?.trim() || 'Untitled stack' : '';
  const hasGroupTitle = slide.type === 'stack' && !!slide.group.title?.trim();

  return (
    <div class="focus-overlay no-print">
      <section
        class="focus-stage"
        role="dialog"
        aria-modal="true"
        aria-label="Focus walkthrough"
        tabIndex={-1}
      >
        <header class="focus-stage__head">
          <div class="focus-stage__heading">
            <span class="eyebrow">Focus walkthrough</span>
            <div class="focus-stage__meta">
              <span class={`focus-stage__tab focus-stage__tab--${accent}`}>{slide.column.title}</span>
              <span class="focus-stage__progress">
                {index + 1} of {total}
              </span>
            </div>
          </div>
          {isFacilitator ? (
            <button class="btn btn--small btn--ghost" type="button" disabled={busy} onClick={onExit}>
              Exit focus
            </button>
          ) : (
            <span class="muted focus-stage__following">Following presenter</span>
          )}
        </header>

        <div class="focus-stage__body">
          {slide.type === 'stack' ? (
            <div class="focus-slide focus-slide--stack">
              <div class="focus-slide__group-head">
                <div class="focus-slide__group-heading">
                  <span class="eyebrow">Grouped feedback</span>
                  {editingGroupTitle ? (
                    <form
                      class="inline-form focus-slide__title-form"
                      onSubmit={(event) => onSaveGroupTitle(slide.group, event)}
                    >
                      <label class="visually-hidden" htmlFor={`focus-group-title-${slide.group.id}`}>
                        Group title
                      </label>
                      <input
                        class="input focus-slide__title-input"
                        id={`focus-group-title-${slide.group.id}`}
                        type="text"
                        maxLength={200}
                        placeholder="Add a group title"
                        value={editGroupTitle}
                        onInput={(event) => onGroupTitleChange((event.target as HTMLInputElement).value)}
                        onKeyDown={(event) => {
                          if (event.key === 'Escape') {
                            event.preventDefault();
                            event.stopPropagation();
                            onCancelGroupTitleEdit();
                          }
                        }}
                      />
                      <button
                        class="icon-btn"
                        type="submit"
                        title="Save group title"
                        aria-label="Save group title"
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
                        onClick={onCancelGroupTitleEdit}
                      >
                        <svg class="icon-btn__icon" viewBox="0 0 24 24" aria-hidden="true">
                          <path d="M6 6l12 12" />
                          <path d="M18 6L6 18" />
                        </svg>
                      </button>
                    </form>
                  ) : (
                    <h2 class="focus-slide__group-title">
                      {canEditGroupTitle ? (
                        <button
                          class="focus-slide__title-edit"
                          type="button"
                          title="Edit group title"
                          aria-label={`Edit group title: ${groupTitle}`}
                          disabled={busy}
                          onClick={() => onStartGroupTitleEdit(slide.group)}
                        >
                          <span
                            class={{
                              'focus-slide__title-text': true,
                              'focus-slide__title-text--untitled': !hasGroupTitle,
                            }}
                          >
                            {groupTitle}
                          </span>
                          <svg
                            class="icon-btn__icon focus-slide__title-edit-icon"
                            viewBox="0 0 24 24"
                            aria-hidden="true"
                          >
                            <path d="M4 20h4l10-10-4-4L4 16v4z" />
                            <path d="M13.5 6.5l4 4" />
                          </svg>
                        </button>
                      ) : (
                        <span
                          class={{
                            'focus-slide__title-text': true,
                            'focus-slide__title-text--untitled': !hasGroupTitle,
                          }}
                        >
                          {groupTitle}
                        </span>
                      )}
                    </h2>
                  )}
                </div>
                <span class="muted">
                  {slide.items.length} card{slide.items.length === 1 ? '' : 's'}
                </span>
              </div>
              <div class="focus-slide__cards">
                {slide.items.map((item) =>
                  renderFocusCard(item, speakerParticipantId, canReact, busy, onToggleReaction),
                )}
              </div>
            </div>
          ) : (
            <div class="focus-slide focus-slide--card">
              <span class="eyebrow">Feedback</span>
              {renderFocusCard(slide.item, speakerParticipantId, canReact, busy, onToggleReaction)}
            </div>
          )}
        </div>

        <footer class="focus-stage__foot">
          <div class="focus-owners" role="group" aria-label="Card owners">
            <span class="focus-owners__label">Owners</span>
            {owners.map((owner) => {
              const speaking = owner.id === speakerParticipantId;
              return (
                <button
                  class={{ 'focus-owner': true, 'focus-owner--speaking': speaking }}
                  type="button"
                  key={owner.id}
                  aria-pressed={speaking ? 'true' : 'false'}
                  disabled={!isFacilitator || busy}
                  onClick={() => onSelectOwner(owner.id)}
                >
                  <span class="focus-owner__avatar" aria-hidden="true">
                    {initials(owner.displayName)}
                  </span>
                  {owner.displayName}
                </button>
              );
            })}
            {hasAnonymous ? (
              <span class="focus-owner focus-owner--anonymous">
                <span class="focus-owner__avatar" aria-hidden="true">
                  ?
                </span>
                Anonymous
              </span>
            ) : null}
            {owners.length === 0 && !hasAnonymous ? (
              <span class="muted">No named owners</span>
            ) : null}
          </div>

          {isFacilitator ? (
            <div class="focus-stage__nav">
              {owners.length > 1 ? (
                <button class="btn btn--small" type="button" disabled={busy} onClick={onNextOwner}>
                  Next owner
                </button>
              ) : null}
              <button class="btn btn--small" type="button" disabled={busy || index <= 0} onClick={onPrev}>
                ← Previous
              </button>
              <button
                class="btn btn--primary btn--small"
                type="button"
                disabled={busy || index >= total - 1}
                onClick={onNext}
              >
                Next →
              </button>
            </div>
          ) : null}
        </footer>
      </section>
    </div>
  );
}
