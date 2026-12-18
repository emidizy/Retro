import { h } from '@stencil/core';
import type { FeedbackItem } from '../../../models/feedback';
import type { Participant, RetrospectiveDetail, ReviewFilterType, ReviewState } from '../../../models/retrospectives';
import { initials } from '../../../utils/format';

export interface ReviewBarProps {
  detail: RetrospectiveDetail;
  isFacilitator: boolean;
  busy: boolean;
  reviewState: ReviewState;
  filterParticipants: Participant[];
  speakerCandidates: Participant[];
  anonymousCount: number;
  visibleFeedback: FeedbackItem[];
  spokenParticipantIds: string[];
  focusAvailable: boolean;
  onToggle: () => void;
  onStartFocus: () => void;
  onFilterChange: (filter: ReviewFilterType, participantId?: string | null) => void;
  onPickSpeaker: () => void;
  onReset: () => void;
}

export function renderReviewBar({
  detail,
  isFacilitator,
  busy,
  reviewState,
  filterParticipants,
  speakerCandidates,
  anonymousCount,
  visibleFeedback,
  spokenParticipantIds,
  focusAvailable,
  onToggle,
  onStartFocus,
  onFilterChange,
  onPickSpeaker,
  onReset,
}: ReviewBarProps) {
  const active = reviewState.active;
  const totalCards = detail.feedback.length;
  const visibleCount = visibleFeedback.length;
  const selectedParticipant =
    filterParticipants.find((participant) => participant.id === reviewState.filterParticipantId) ??
    detail.participants.find((participant: Participant) => participant.id === reviewState.filterParticipantId);
  const speaker = detail.participants.find(
    (participant: Participant) => participant.id === reviewState.speakerParticipantId,
  );
  const spokenCandidates = speakerCandidates.filter((participant) =>
    spokenParticipantIds.includes(participant.id),
  ).length;

  if (!active && !isFacilitator) {
    return null;
  }

  let readout: string;
  if (!active) {
    readout = 'Filter cards by participant and pick random speakers during discussion.';
  } else if (reviewState.filter === 'Participant' && selectedParticipant) {
    readout = `Showing ${visibleCount} card${visibleCount === 1 ? '' : 's'} by ${selectedParticipant.displayName}`;
  } else if (reviewState.filter === 'Anonymous') {
    readout = `Showing ${visibleCount} anonymous card${visibleCount === 1 ? '' : 's'}`;
  } else if (speaker) {
    readout = `Speaking now: ${speaker.displayName}`;
  } else {
    readout = 'All participants visible';
  }

  if (active && speaker && reviewState.filter !== 'All') {
    readout = `${readout} · Speaking now: ${speaker.displayName}`;
  }

  if (active && reviewState.filter === 'All' && !speaker) {
    readout = visibleCount === totalCards
      ? 'All participants visible'
      : `${visibleCount} of ${totalCards} cards visible`;
  }

  return (
    <section class="review-bar no-print" aria-label="Review mode">
      <div class="review-bar__head">
        <div class="review-bar__heading">
          <span class="eyebrow">Review mode</span>
          <span
            class={{
              'review-bar__readout': true,
              'review-bar__readout--active': active && (reviewState.filter !== 'All' || !!speaker),
            }}
          >
            {readout}
          </span>
        </div>
        {isFacilitator ? (
          <div class="review-bar__actions">
            {active ? (
              <button
                class="btn btn--small"
                type="button"
                disabled={busy || !focusAvailable || reviewState.focusActive}
                title="Walk through the board left to right, one group or card at a time."
                onClick={onStartFocus}
              >
                {reviewState.focusActive ? 'Focus active' : 'Start focus'}
              </button>
            ) : null}
            <button
              class={{ 'btn': true, 'btn--small': true, 'btn--primary': !active }}
              type="button"
              aria-pressed={active ? 'true' : 'false'}
              disabled={busy}
              onClick={onToggle}
            >
              {active ? 'Exit review mode' : 'Start review mode'}
            </button>
          </div>
        ) : null}
      </div>

      {active && isFacilitator ? (
        <div class="review-bar__controls">
          <div class="review-filters" role="group" aria-label="Filter cards by participant">
            <span class="review-bar__label">Show</span>
            <button
              class="filter-chip"
              type="button"
              aria-pressed={reviewState.filter === 'All' ? 'true' : 'false'}
              disabled={busy}
              onClick={() => onFilterChange('All')}
            >
              All participants
            </button>
            {filterParticipants.map((participant) => (
              <button
                class="filter-chip"
                type="button"
                aria-pressed={
                  reviewState.filter === 'Participant' && reviewState.filterParticipantId === participant.id
                    ? 'true'
                    : 'false'
                }
                disabled={busy}
                key={participant.id}
                onClick={() => onFilterChange('Participant', participant.id)}
              >
                <span class="filter-chip__avatar" aria-hidden="true">
                  {initials(participant.displayName)}
                </span>
                {participant.displayName}
              </button>
            ))}
            {anonymousCount > 0 ? (
              <button
                class="filter-chip"
                type="button"
                aria-pressed={reviewState.filter === 'Anonymous' ? 'true' : 'false'}
                disabled={busy}
                onClick={() => onFilterChange('Anonymous')}
              >
                <span class="filter-chip__avatar" aria-hidden="true">
                  ?
                </span>
                Anonymous
              </button>
            ) : null}
          </div>

          <div class="review-speaker">
            {speakerCandidates.length > 0 ? (
              <span class="muted review-bar__spoken">
                {spokenCandidates}/{speakerCandidates.length} spoken
              </span>
            ) : null}
            <button
              class="btn btn--small"
              type="button"
              disabled={busy || speakerCandidates.length === 0}
              title={
                speakerCandidates.length === 0
                  ? 'No visible non-anonymous cards to pick a speaker from.'
                  : 'Already-spoken participants are skipped until everyone has had a turn.'
              }
              onClick={onPickSpeaker}
            >
              Pick random speaker
            </button>
            <button class="btn btn--small btn--ghost" type="button" disabled={busy} onClick={onReset}>
              Reset
            </button>
          </div>
        </div>
      ) : null}
    </section>
  );
}
