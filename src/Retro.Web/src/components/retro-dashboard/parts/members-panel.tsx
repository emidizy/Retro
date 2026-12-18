import { h } from '@stencil/core';
import type { Team } from '../../../models/teams';
import type { TeamAccessScope, WorkspaceMember, WorkspaceRole } from '../../../models/workspaces';
import { initials } from '../../../utils/format';

export interface MembersPanelProps {
  members: WorkspaceMember[];
  teams: Team[];
  canManage: boolean;
  busy: boolean;
  newMemberEmail: string;
  newMemberRole: WorkspaceRole;
  newMemberTeamAccessScope: TeamAccessScope;
  newMemberTeamIds: string[];
  onNewMemberEmailChange: (value: string) => void;
  onNewMemberRoleChange: (role: WorkspaceRole) => void;
  onNewMemberTeamAccessScopeChange: (scope: TeamAccessScope) => void;
  onToggleNewMemberTeam: (teamId: string, selected: boolean) => void;
  onSubmit: (event: Event) => void;
  onRemoveMember: (member: WorkspaceMember) => void;
}

function memberAccessLabel(member: WorkspaceMember, teams: Team[]): string {
  if (member.role === 'Owner' || member.role === 'Admin' || member.teamAccessScope === 'AllTeams') {
    return 'All teams';
  }

  const teamNames = member.teamIds
    .map((teamId) => teams.find((team) => team.id === teamId)?.name)
    .filter((name): name is string => Boolean(name));
  return teamNames.length > 0 ? `Teams: ${teamNames.join(', ')}` : 'No teams assigned';
}

export function renderMembersPanel({
  members,
  teams,
  canManage,
  busy,
  newMemberEmail,
  newMemberRole,
  newMemberTeamAccessScope,
  newMemberTeamIds,
  onNewMemberEmailChange,
  onNewMemberRoleChange,
  onNewMemberTeamAccessScopeChange,
  onToggleNewMemberTeam,
  onSubmit,
  onRemoveMember,
}: MembersPanelProps) {
  return (
    <div class="panel">
      <div class="panel__header">
        <h2>Members</h2>
        <span class="badge">{members.length}</span>
      </div>
      <div class="panel__body">
        <ul class="member-list">
          {members.map((member) => (
            <li class="member-row" key={member.id}>
              <span class="avatar" aria-hidden="true">
                {initials(member.displayName)}
              </span>
              <div class="member-row__identity">
                <strong>{member.displayName}</strong>
                {member.email ? <span class="muted">{member.email}</span> : null}
                <span class="member-row__access">{memberAccessLabel(member, teams)}</span>
              </div>
              <span class="badge">{member.role}</span>
              {canManage && member.role !== 'Owner' ? (
                <button
                  class="btn btn--small btn--danger"
                  type="button"
                  disabled={busy}
                  onClick={() => onRemoveMember(member)}
                >
                  Remove
                </button>
              ) : null}
            </li>
          ))}
        </ul>

        {canManage ? (
          <form class="dashboard__form" onSubmit={onSubmit}>
            <label class="field__label" htmlFor="new-member">
              Add member by email
            </label>
            <div class="inline-form">
              <input
                class="input"
                id="new-member"
                type="email"
                required
                placeholder="person@example.com"
                disabled={busy}
                value={newMemberEmail}
                onInput={(event) => onNewMemberEmailChange((event.target as HTMLInputElement).value)}
              />
              <select
                class="select"
                aria-label="Member role"
                disabled={busy}
                onChange={(event) => onNewMemberRoleChange((event.target as HTMLSelectElement).value as WorkspaceRole)}
              >
                <option value="Member" selected={newMemberRole === 'Member'}>
                  Member
                </option>
                <option value="Admin" selected={newMemberRole === 'Admin'}>
                  Admin
                </option>
              </select>
              <button class="btn btn--primary" type="submit" disabled={busy}>
                Add member
              </button>
            </div>
            {newMemberRole === 'Admin' ? (
              <p class="muted dashboard__hint">Admins have access to all teams.</p>
            ) : (
              <fieldset class="team-access-fieldset">
                <legend class="field__label">Team access</legend>
                <label class="checkbox-row">
                  <input
                    type="checkbox"
                    checked={newMemberTeamAccessScope === 'AllTeams'}
                    disabled={busy}
                    onChange={(event) =>
                      onNewMemberTeamAccessScopeChange(
                        (event.target as HTMLInputElement).checked ? 'AllTeams' : 'SelectedTeams',
                      )
                    }
                  />
                  <span>
                    All teams <span class="muted">(includes future teams)</span>
                  </span>
                </label>
                {newMemberTeamAccessScope === 'SelectedTeams' ? (
                  teams.length > 0 ? (
                    <div class="team-access-list">
                      {teams.map((team) => (
                        <label class="checkbox-row" key={team.id}>
                          <input
                            type="checkbox"
                            checked={newMemberTeamIds.includes(team.id)}
                            disabled={busy}
                            onChange={(event) =>
                              onToggleNewMemberTeam(team.id, (event.target as HTMLInputElement).checked)
                            }
                          />
                          <span>{team.name}</span>
                        </label>
                      ))}
                    </div>
                  ) : (
                    <p class="muted dashboard__hint">
                      No teams exist yet. Choose All teams or create a team first.
                    </p>
                  )
                ) : null}
              </fieldset>
            )}
            <p class="muted dashboard__hint">
              The person must have signed in once so their account exists.
            </p>
          </form>
        ) : null}
      </div>
    </div>
  );
}
