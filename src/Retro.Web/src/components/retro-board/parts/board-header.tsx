import { h } from '@stencil/core';
import type { RetrospectiveDetail } from '../../../models/retrospectives';
import { formatDateTime, initials, statusClass, statusLabel, templateLabel } from '../../../utils/format';

export interface BoardHeaderProps {
  detail: RetrospectiveDetail;
  hasParticipant: boolean;
  currentParticipantId: string | null;
  votesRemaining: number;
}

export function renderBoardHeader({ detail, hasParticipant, currentParticipantId, votesRemaining }: BoardHeaderProps) {
  return (
    <header class="panel board-header">
      <div class="board-header__title">
        <p class="eyebrow">
          {detail.workspaceName} / {detail.teamName}
        </p>
        <div class="board-header__heading">
          <h1>{detail.title}</h1>
          <span class={statusClass(detail.status)}>{statusLabel(detail.status)}</span>
        </div>
        <p class="muted board-header__meta">
          {templateLabel(detail.templateType)} · Facilitator {detail.facilitatorDisplayName}
          {detail.startsAt ? ` · Started ${formatDateTime(detail.startsAt)}` : ''}
          {detail.completedAt ? ` · Completed ${formatDateTime(detail.completedAt)}` : ''}
        </p>
      </div>

      <div class="board-header__presence">
        <div class="board-header__presence-head">
          <span class="eyebrow">In the room</span>
          <span class="badge">{detail.participants.length}</span>
          {detail.status === 'Discussing' && hasParticipant ? (
            <span class="board-header__votes">
              Votes left: <strong>{votesRemaining}</strong> / {detail.votesPerParticipant}
            </span>
          ) : null}
        </div>
        <div class="presence">
          {detail.participants.length === 0 ? (
            <span class="muted">No one has joined yet.</span>
          ) : (
            detail.participants.map((participant) => (
              <span
                class={{
                  presence__chip: true,
                  'presence__chip--self': participant.id === currentParticipantId,
                }}
                title={`${participant.displayName}${participant.isFacilitator ? ' (facilitator)' : ''}`}
              >
                <span class="presence__avatar" aria-hidden="true">
                  {participant.isAnonymous ? '?' : initials(participant.displayName)}
                </span>
                <span>{participant.displayName}</span>
                {participant.isFacilitator ? <span class="presence__role">facilitator</span> : null}
              </span>
            ))
          )}
        </div>
      </div>
    </header>
  );
}
