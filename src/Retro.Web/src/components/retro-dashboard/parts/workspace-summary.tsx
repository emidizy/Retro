import { Fragment, h } from '@stencil/core';
import type { Workspace } from '../../../models/workspaces';
import { formatDate } from '../../../utils/format';

export interface WorkspaceSummaryProps {
  selected: Workspace;
  canManage: boolean;
  editingName: boolean;
  nameInput: string;
  busy: boolean;
  nameInputRef: (el: HTMLInputElement | null) => void;
  onNameInput: (value: string) => void;
  onStartRename: () => void;
  onCancelRename: () => void;
  onSubmitRename: (event: Event) => void;
  onManagePlan: () => void;
}

export function renderWorkspaceSummary({
  selected,
  canManage,
  editingName,
  nameInput,
  busy,
  nameInputRef,
  onNameInput,
  onStartRename,
  onCancelRename,
  onSubmitRename,
  onManagePlan,
}: WorkspaceSummaryProps) {
  return (
    <div class="panel dashboard__summary">
      <div class="dashboard__summary-main">
        <div>
          <p class="eyebrow">Selected workspace</p>
          <div class="workspace-name-row">
            {editingName ? (
              <form class="workspace-name-form" onSubmit={onSubmitRename}>
                <label class="visually-hidden" htmlFor="workspace-name">
                  Workspace name
                </label>
                <input
                  ref={nameInputRef}
                  class="input workspace-name-input"
                  id="workspace-name"
                  type="text"
                  maxLength={200}
                  required
                  disabled={busy}
                  value={nameInput}
                  onInput={(event) => onNameInput((event.target as HTMLInputElement).value)}
                  onKeyDown={(event) => {
                    if (event.key === 'Escape') {
                      event.preventDefault();
                      onCancelRename();
                    }
                  }}
                />
                <button
                  class="workspace-name-action workspace-name-action--save"
                  type="submit"
                  disabled={busy}
                  aria-label="Save workspace name"
                  title="Save workspace name"
                >
                  <svg viewBox="0 0 24 24" aria-hidden="true">
                    <path d="M5 12.5l4.2 4.2L19 7" />
                  </svg>
                </button>
                <button
                  class="workspace-name-action"
                  type="button"
                  disabled={busy}
                  aria-label="Cancel workspace name edit"
                  title="Cancel"
                  onClick={onCancelRename}
                >
                  <svg viewBox="0 0 24 24" aria-hidden="true">
                    <path d="M6 6l12 12M18 6L6 18" />
                  </svg>
                </button>
              </form>
            ) : (
              <Fragment>
                <h2>{selected.name}</h2>
                {canManage ? (
                  <button
                    class="workspace-name-edit"
                    type="button"
                    disabled={busy}
                    aria-label="Edit workspace name"
                    title="Edit workspace name"
                    onClick={onStartRename}
                  >
                    <svg viewBox="0 0 24 24" aria-hidden="true">
                      <path d="M4 20h4l10.5-10.5a2.1 2.1 0 0 0-3-3L5 17v3z" />
                      <path d="M13.5 5.5l5 5" />
                    </svg>
                  </button>
                ) : null}
              </Fragment>
            )}
          </div>
          <p class="muted">Created {formatDate(selected.createdAt)}</p>
        </div>
        <div class="dashboard__badges">
          <span class={`badge ${selected.plan === 'Pro' ? 'badge--plan-pro' : 'badge--plan-free'}`}>
            {selected.plan} plan
          </span>
          <span class="badge">{selected.role}</span>
        </div>
      </div>
      <div class="dashboard__summary-actions">
        <button class="btn btn--small" type="button" onClick={onManagePlan}>
          {selected.role === 'Owner' ? 'Manage plan' : 'View plan'}
        </button>
      </div>
    </div>
  );
}
