import { Fragment, h } from '@stencil/core';
import type { PlanLimit } from '../../../models/plans';
import type { Workspace } from '../../../models/workspaces';
import { formatDate } from '../../../utils/format';
import { formatLimitUsage } from '../../../utils/plans';

export interface WorkspaceSummaryProps {
  selected: Workspace;
  planLimit: PlanLimit | null;
  accessibleTeamCount: number;
  canManage: boolean;
  editingName: boolean;
  nameInput: string;
  busy: boolean;
  nameInputRef: (el: HTMLInputElement | null) => void;
  onNameInput: (value: string) => void;
  onStartRename: () => void;
  onCancelRename: () => void;
  onSubmitRename: (event: Event) => void;
  canDelete: boolean;
  onDelete: () => void;
  onManagePlan: () => void;
}

function meterLevel(used: number, max: number | null): 'ok' | 'warning' | 'full' | 'unlimited' {
  if (max === null) {
    return 'unlimited';
  }

  if (used >= max) {
    return 'full';
  }

  return used / max >= 0.75 ? 'warning' : 'ok';
}

function meterWidth(used: number, max: number | null): string {
  if (max === null || max <= 0) {
    return '0%';
  }

  return `${Math.min(100, Math.round((used / max) * 100))}%`;
}

export function renderWorkspaceSummary({
  selected,
  planLimit,
  accessibleTeamCount,
  canManage,
  editingName,
  nameInput,
  busy,
  nameInputRef,
  onNameInput,
  onStartRename,
  onCancelRename,
  onSubmitRename,
  canDelete,
  onDelete,
  onManagePlan,
}: WorkspaceSummaryProps) {
  const accessNote =
    accessibleTeamCount < selected.teamCount
      ? `You have access to ${accessibleTeamCount} of ${selected.teamCount} teams`
      : null;
  const hasUsageLimits =
    planLimit !== null &&
    (planLimit.maxTeamsPerWorkspace !== null || planLimit.maxMembersPerWorkspace !== null);
  const teamLevel = planLimit ? meterLevel(selected.teamCount, planLimit.maxTeamsPerWorkspace) : 'unlimited';
  const memberLevel = planLimit ? meterLevel(selected.memberCount, planLimit.maxMembersPerWorkspace) : 'unlimited';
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
          <p class="muted workspace-summary__meta">
            Created {formatDate(selected.createdAt)}
            {accessNote ? ` · ${accessNote}` : ''}
          </p>
        </div>
        <div class="dashboard__badges">
          <span class={`badge ${selected.plan === 'Pro' ? 'badge--plan-pro' : 'badge--plan-free'}`}>
            {selected.plan} plan
          </span>
          <span class="badge">{selected.role}</span>
        </div>
      </div>
      <div class="dashboard__summary-actions">
        {canDelete ? (
          <button class="btn btn--small btn--danger" type="button" disabled={busy} onClick={onDelete}>
            Delete workspace
          </button>
        ) : null}
        <button class="btn btn--small" type="button" onClick={onManagePlan}>
          {selected.role === 'Owner' ? 'Manage plan' : 'View plan'}
        </button>
      </div>

      {hasUsageLimits && planLimit ? (
        <div class="workspace-usage">
          <div class="workspace-usage__head">
            <span class="eyebrow">Plan usage</span>
            <span class="muted">{selected.plan} plan limits</span>
          </div>
          <div class="workspace-usage__metrics">
            <div class={`usage-meter usage-meter--${teamLevel}`}>
              <div class="usage-meter__row">
                <span class="muted">Teams</span>
                <strong>{formatLimitUsage(selected.teamCount, planLimit.maxTeamsPerWorkspace)}</strong>
              </div>
              {planLimit.maxTeamsPerWorkspace !== null ? (
                <div class="usage-meter__track" aria-hidden="true">
                  <div
                    class={`usage-meter__fill usage-meter__fill--${teamLevel}`}
                    style={{ width: meterWidth(selected.teamCount, planLimit.maxTeamsPerWorkspace) }}
                  ></div>
                </div>
              ) : null}
            </div>
            <div class={`usage-meter usage-meter--${memberLevel}`}>
              <div class="usage-meter__row">
                <span class="muted">Members</span>
                <strong>{formatLimitUsage(selected.memberCount, planLimit.maxMembersPerWorkspace)}</strong>
              </div>
              {planLimit.maxMembersPerWorkspace !== null ? (
                <div class="usage-meter__track" aria-hidden="true">
                  <div
                    class={`usage-meter__fill usage-meter__fill--${memberLevel}`}
                    style={{ width: meterWidth(selected.memberCount, planLimit.maxMembersPerWorkspace) }}
                  ></div>
                </div>
              ) : null}
            </div>
          </div>
        </div>
      ) : null}
    </div>
  );
}
