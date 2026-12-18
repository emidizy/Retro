import { h } from '@stencil/core';
import type { Workspace } from '../../../models/workspaces';
import { formatDate } from '../../../utils/format';

export interface WorkspaceSummaryProps {
  selected: Workspace;
  onManagePlan: () => void;
}

export function renderWorkspaceSummary({ selected, onManagePlan }: WorkspaceSummaryProps) {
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
        <button class="btn btn--small" type="button" onClick={onManagePlan}>
          {selected.role === 'Owner' ? 'Manage plan' : 'View plan'}
        </button>
      </div>
    </div>
  );
}
