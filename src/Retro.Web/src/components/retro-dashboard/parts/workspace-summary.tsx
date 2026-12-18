import { h } from '@stencil/core';
import type { Workspace } from '../../../models/workspaces';
import { formatDate } from '../../../utils/format';

export interface WorkspaceSummaryProps {
  selected: Workspace;
  busy: boolean;
  onTogglePlan: () => void;
}

export function renderWorkspaceSummary({ selected, busy, onTogglePlan }: WorkspaceSummaryProps) {
  return (
    <div class="panel dashboard__summary">
      <div class="dashboard__summary-main">
        <div>
          <p class="eyebrow">Selected workspace</p>
          <h2>{selected.name}</h2>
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
        {selected.role === 'Owner' ? (
          <button class="btn" type="button" disabled={busy} onClick={onTogglePlan}>
            {selected.plan === 'Free' ? 'Switch to Pro (manual)' : 'Switch to Free (manual)'}
          </button>
        ) : (
          <span class="muted">Only the owner can change the plan.</span>
        )}
      </div>
    </div>
  );
}
