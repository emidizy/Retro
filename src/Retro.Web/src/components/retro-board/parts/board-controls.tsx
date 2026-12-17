import { Fragment, h } from '@stencil/core';
import type { RetrospectiveDetail } from '../../../models/retrospectives';
import { formatDateTime } from '../../../utils/format';

export interface BoardControlsProps {
  detail: RetrospectiveDetail;
  isFacilitator: boolean;
  busy: boolean;
  invitationLink: string | null;
  copiedInvite: boolean;
  onTransition: (kind: 'start' | 'discuss' | 'complete') => void;
  onToggleLock: () => void;
  onGenerateInvite: () => void;
  onCopyInvite: () => void;
  onRevokeInvite: () => void;
  onViewSummary: () => void;
}

export function renderBoardControls({
  detail,
  isFacilitator,
  busy,
  invitationLink,
  copiedInvite,
  onTransition,
  onToggleLock,
  onGenerateInvite,
  onCopyInvite,
  onRevokeInvite,
  onViewSummary,
}: BoardControlsProps) {
  if (!isFacilitator) {
    return null;
  }

  const isCompleted = detail.status === 'Completed';

  return (
    <div class="board-controls">
      <div class="board-controls__stages">
        {detail.status === 'Draft' ? (
          <button class="btn btn--primary" type="button" disabled={busy} onClick={() => onTransition('start')}>
            Start session
          </button>
        ) : null}

        {detail.status === 'Collecting' ? (
          <Fragment>
            <button class="btn btn--primary" type="button" disabled={busy} onClick={() => onTransition('discuss')}>
              Move to discussion
            </button>
            <button class="btn" type="button" disabled={busy} onClick={onToggleLock}>
              {detail.isFeedbackLocked ? 'Unlock submissions' : 'Lock submissions'}
            </button>
          </Fragment>
        ) : null}

        {detail.status === 'Discussing' ? (
          <Fragment>
            <button class="btn btn--primary" type="button" disabled={busy} onClick={() => onTransition('complete')}>
              Complete session
            </button>
            <button class="btn" type="button" disabled={busy} onClick={onToggleLock}>
              {detail.isFeedbackLocked ? 'Unlock submissions' : 'Lock submissions'}
            </button>
          </Fragment>
        ) : null}

        {isCompleted ? (
          <button class="btn btn--primary" type="button" onClick={onViewSummary}>
            View summary
          </button>
        ) : null}
      </div>

      {!isCompleted ? (
        <div class="board-controls__invite">
          <button class="btn btn--small" type="button" disabled={busy} onClick={onGenerateInvite}>
            {detail.invitationIsActive ? 'New invite link' : 'Generate invite link'}
          </button>
          {invitationLink ? (
            <div class="invite-link">
              <input
                class="input"
                type="text"
                readOnly
                aria-label="Invitation link"
                value={invitationLink}
                onFocus={(event) => (event.target as HTMLInputElement).select()}
              />
              <button class="btn btn--small" type="button" onClick={onCopyInvite}>
                {copiedInvite ? 'Copied' : 'Copy'}
              </button>
              <button class="btn btn--small btn--danger" type="button" disabled={busy} onClick={onRevokeInvite}>
                Revoke
              </button>
            </div>
          ) : detail.invitationIsActive ? (
            <span class="muted">Invitation active until {formatDateTime(detail.invitationExpiresAt)}</span>
          ) : null}
        </div>
      ) : null}
    </div>
  );
}
