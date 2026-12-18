import { h } from '@stencil/core';
import type { PlanLimit } from '../../../models/plans';
import type { Workspace } from '../../../models/workspaces';
import { describeFreePlan } from '../../../utils/plans';

export interface WorkspacesPanelProps {
  workspaces: Workspace[];
  selectedWorkspaceId: string | null;
  freePlan: PlanLimit | null;
  busy: boolean;
  newWorkspaceName: string;
  onSelectWorkspace: (workspaceId: string) => void;
  onNewWorkspaceNameChange: (value: string) => void;
  onSubmit: (event: Event) => void;
}

export function renderWorkspacesPanel({
  workspaces,
  selectedWorkspaceId,
  freePlan,
  busy,
  newWorkspaceName,
  onSelectWorkspace,
  onNewWorkspaceNameChange,
  onSubmit,
}: WorkspacesPanelProps) {
  return (
    <aside class="panel dashboard__workspaces">
      <div class="panel__header">
        <h2>Workspaces</h2>
        <span class="badge">{workspaces.length}</span>
      </div>
      <div class="panel__body">
        {workspaces.length === 0 ? (
          <p class="empty-state">No workspaces yet.</p>
        ) : (
          <ul class="workspace-list">
            {workspaces.map((workspace) => (
              <li key={workspace.id}>
                <button
                  type="button"
                  class={{
                    'workspace-item': true,
                    'workspace-item--active': workspace.id === selectedWorkspaceId,
                  }}
                  onClick={() => onSelectWorkspace(workspace.id)}
                >
                  <span class="workspace-item__name">{workspace.name}</span>
                  <span class="workspace-item__meta">
                    <span class={`badge ${workspace.plan === 'Pro' ? 'badge--plan-pro' : 'badge--plan-free'}`}>
                      {workspace.plan}
                    </span>
                    <span class="muted">
                      {workspace.memberCount} members · {workspace.teamCount} teams
                    </span>
                  </span>
                </button>
              </li>
            ))}
          </ul>
        )}

        <form class="dashboard__form" onSubmit={onSubmit}>
          <label class="field__label" htmlFor="new-workspace">
            New workspace
          </label>
          <div class="inline-form">
            <input
              class="input"
              id="new-workspace"
              type="text"
              maxLength={200}
              required
              placeholder="Workspace name"
              disabled={busy}
              value={newWorkspaceName}
              onInput={(event) => onNewWorkspaceNameChange((event.target as HTMLInputElement).value)}
            />
            <button class="btn btn--primary" type="submit" disabled={busy}>
              Add
            </button>
          </div>
          {freePlan ? <p class="muted dashboard__hint">{describeFreePlan(freePlan)}</p> : null}
        </form>
      </div>
    </aside>
  );
}
