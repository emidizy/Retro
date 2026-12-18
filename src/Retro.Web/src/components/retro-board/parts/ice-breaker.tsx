import { Fragment, h } from '@stencil/core';
import type { Participant, RetrospectiveDetail } from '../../../models/retrospectives';
import { initials } from '../../../utils/format';

export interface IceBreakerProps {
  detail: RetrospectiveDetail;
  isFacilitator: boolean;
  currentParticipantId: string | null;
  busy: boolean;
  onNextTopic: () => void;
  onNextSpeaker: () => void;
  onStartDiscussion: () => void;
  onSkip: () => void;
}

export function renderIceBreaker({
  detail,
  isFacilitator,
  currentParticipantId,
  busy,
  onNextTopic,
  onNextSpeaker,
  onStartDiscussion,
  onSkip,
}: IceBreakerProps) {
  const state = detail.iceBreaker;
  const participantsById = new Map(detail.participants.map((participant) => [participant.id, participant]));
  const turnOrder = state.turnOrder
    .map((participantId) => participantsById.get(participantId))
    .filter((participant): participant is Participant => !!participant);
  const currentSpeaker = state.currentSpeakerParticipantId
    ? participantsById.get(state.currentSpeakerParticipantId) ?? null
    : null;
  const currentIndex = state.currentSpeakerParticipantId
    ? state.turnOrder.indexOf(state.currentSpeakerParticipantId)
    : -1;

  return (
    <section class="ice-breaker" aria-labelledby="ice-breaker-title">
      <header class="ice-breaker__head">
        <div>
          <span class="eyebrow">Ice breaker · before discussion</span>
          <h2 id="ice-breaker-title">One minute, one story</h2>
          <p class="muted ice-breaker__intro">
            A quick warm-up — share a short story on the topic, then pass the turn.
          </p>
        </div>
      </header>

      <div class="ice-breaker__topic" aria-live="polite">
        <span class="eyebrow">Random topic</span>
        <p class="ice-breaker__topic-text">
          <span>{state.topic || 'Waiting for the first topic…'}</span>
        </p>
      </div>

      <div class="ice-breaker__turn-row">
        <div class="ice-breaker__speaker">
          {currentSpeaker ? (
            <>
              <span class="ice-breaker__speaker-avatar" aria-hidden="true">
                {currentSpeaker.isAnonymous ? '?' : initials(currentSpeaker.displayName)}
              </span>
              <div class="ice-breaker__speaker-copy">
                <span class="eyebrow">Speaking now</span>
                <strong>{currentSpeaker.displayName}</strong>
                {currentIndex >= 0 && turnOrder.length > 0 ? (
                  <span class="muted">
                    Turn {currentIndex + 1} of {turnOrder.length}
                    {currentSpeaker.id === currentParticipantId ? ' · you' : ''}
                  </span>
                ) : null}
              </div>
            </>
          ) : (
            <p class="muted">No participants to call on yet.</p>
          )}
        </div>

        {turnOrder.length > 0 ? (
          <div class="ice-breaker__turn-order" role="group" aria-label="Turn order">
            {turnOrder.map((participant) => (
              <span
                class={{
                  'ice-breaker__turn-chip': true,
                  'ice-breaker__turn-chip--current': participant.id === state.currentSpeakerParticipantId,
                }}
                title={`${participant.displayName}${participant.id === currentParticipantId ? ' (you)' : ''}`}
                key={participant.id}
              >
                <span class="ice-breaker__turn-avatar" aria-hidden="true">
                  {participant.isAnonymous ? '?' : initials(participant.displayName)}
                </span>
                {participant.displayName}
              </span>
            ))}
          </div>
        ) : null}
      </div>

      {isFacilitator ? (
        <div class="ice-breaker__actions">
          <div class="ice-breaker__actions-group">
            <button class="btn" type="button" disabled={busy} onClick={onNextTopic}>
              Next topic
            </button>
            <button
              class="btn"
              type="button"
              disabled={busy || turnOrder.length <= 1}
              onClick={onNextSpeaker}
            >
              Next speaker
            </button>
          </div>
          <div class="ice-breaker__actions-group ice-breaker__actions-group--end">
            <button class="btn btn--ghost" type="button" disabled={busy} onClick={onSkip}>
              Skip ice breaker
            </button>
            <button class="btn btn--primary" type="button" disabled={busy} onClick={onStartDiscussion}>
              Start discussion
            </button>
          </div>
        </div>
      ) : (
        <p class="muted ice-breaker__waiting">
          The facilitator will move the team into discussion when everyone is ready.
        </p>
      )}
    </section>
  );
}
