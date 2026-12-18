import { h } from '@stencil/core';
import type { Workspace } from '../../../models/workspaces';
import { formatDate } from '../../../utils/format';

export interface WorkspaceSummaryProps {
  selected: Workspace;
}

export function renderWorkspaceSummary({ selected }: WorkspaceSummaryProps) {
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
    </div>
  );
}
