import { h } from '@stencil/core';
import type { Team } from '../../../models/teams';

export interface TeamsPanelProps {
  teams: Team[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
  canManage: boolean;
  busy: boolean;
  newTeamName: string;
  onPreviousPage: () => void;
  onNextPage: () => void;
  onNewTeamNameChange: (value: string) => void;
  onSubmit: (event: Event) => void;
  onOpenTeam: (teamId: string) => void;
}

export function renderTeamsPanel({
  teams,
  totalCount,
  page,
  pageSize,
  totalPages,
  canManage,
  busy,
  newTeamName,
  onPreviousPage,
  onNextPage,
  onNewTeamNameChange,
  onSubmit,
  onOpenTeam,
}: TeamsPanelProps) {
  const showingStart = totalCount === 0 ? 0 : (page - 1) * pageSize + 1;
  const showingEnd = Math.min(page * pageSize, totalCount);

  return (
    <div class="panel">
      <div class="panel__header">
        <h2>Teams</h2>
        <span class="badge">{totalCount}</span>
      </div>
      <div class="panel__body">
        {teams.length === 0 ? (
          <p class="empty-state">No teams yet. Create one to start running retrospectives.</p>
        ) : (
          <ul class="team-list">
            {teams.map((team) => (
              <li class="team-row" key={team.id}>
                <div>
                  <strong>{team.name}</strong>
                  <p class="muted">{team.workspaceName}</p>
                </div>
                <button class="btn btn--small" type="button" onClick={() => onOpenTeam(team.id)}>
                  Open team
                </button>
              </li>
            ))}
          </ul>
        )}

        {totalPages > 1 ? (
          <div class="teams-panel__pager">
            <p class="muted teams-panel__pager-summary">
              Showing {showingStart}–{showingEnd} of {totalCount} teams
            </p>
            <div class="teams-panel__pager-controls">
              <button
                class="btn btn--small"
                type="button"
                disabled={page <= 1}
                onClick={onPreviousPage}
              >
                Previous
              </button>
              <span class="muted teams-panel__pager-position">
                Page {page} of {totalPages}
              </span>
              <button
                class="btn btn--small"
                type="button"
                disabled={page >= totalPages}
                onClick={onNextPage}
              >
                Next
              </button>
            </div>
          </div>
        ) : null}

        {canManage ? (
          <form class="dashboard__form" onSubmit={onSubmit}>
            <label class="field__label" htmlFor="new-team">
              New team
            </label>
            <div class="inline-form">
              <input
                class="input"
                id="new-team"
                type="text"
                maxLength={200}
                required
                placeholder="Team name"
                disabled={busy}
                value={newTeamName}
                onInput={(event) => onNewTeamNameChange((event.target as HTMLInputElement).value)}
              />
              <button class="btn btn--primary" type="submit" disabled={busy}>
                Create team
              </button>
            </div>
          </form>
        ) : (
          <p class="notice">Only workspace owners and admins can create teams.</p>
        )}
      </div>
    </div>
  );
}
