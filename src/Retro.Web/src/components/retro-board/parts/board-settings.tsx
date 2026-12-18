import { h } from '@stencil/core';

export interface BoardSettingsProps {
  open: boolean;
  busy: boolean;
  votesDraft: string;
  error: string | null;
  onToggle: (event: Event) => void;
  onVotesDraftChange: (value: string) => void;
  onSaveVotes: (event: Event) => void;
}

export function renderBoardSettings({
  open,
  busy,
  votesDraft,
  error,
  onToggle,
  onVotesDraftChange,
  onSaveVotes,
}: BoardSettingsProps) {
  return (
    <div class="board-settings">
      <button
        class={{ 'icon-btn': true, 'icon-btn--active': open, 'board-settings__toggle': true }}
        type="button"
        title="Session settings"
        aria-label="Session settings"
        aria-expanded={open}
        aria-haspopup="dialog"
        disabled={busy}
        onClick={(event) => onToggle(event)}
      >
        <svg class="icon-btn__icon" viewBox="0 0 24 24" aria-hidden="true">
          <circle cx="12" cy="12" r="3" />
          <path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 1 1-4 0v-.09a1.65 1.65 0 0 0-1.08-1.51 1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 1 1 0-4h.09a1.65 1.65 0 0 0 1.51-1.08 1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06a1.65 1.65 0 0 0 1.82.33h.01A1.65 1.65 0 0 0 10 3.09V3a2 2 0 1 1 4 0v.09a1.65 1.65 0 0 0 1 1.51h.01a1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82v.01a1.65 1.65 0 0 0 1.51 1H21a2 2 0 1 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1Z" />
        </svg>
      </button>

      {open ? (
        <div class="settings-menu" role="dialog" aria-label="Session settings">
          <div class="settings-menu__header">
            <span class="eyebrow">Session settings</span>
          </div>

          <form class="settings-item" onSubmit={(event) => onSaveVotes(event)}>
            <div class="settings-item__copy">
              <strong>Votes per participant</strong>
              <span class="muted">How many votes each person can cast during discussion.</span>
            </div>
            <div class="settings-item__control">
              <label class="visually-hidden" htmlFor="votes-per-participant">
                Votes per participant
              </label>
              <input
                class="input"
                id="votes-per-participant"
                type="number"
                min={1}
                max={50}
                step={1}
                disabled={busy}
                value={votesDraft}
                onInput={(event) => onVotesDraftChange((event.target as HTMLInputElement).value)}
              />
              <button
                class="btn btn--primary btn--small"
                type="submit"
                disabled={busy || !votesDraft.trim()}
              >
                Save
              </button>
            </div>
            {error ? (
              <p class="error-banner settings-item__error" role="alert">
                {error}
              </p>
            ) : null}
          </form>
        </div>
      ) : null}
    </div>
  );
}
