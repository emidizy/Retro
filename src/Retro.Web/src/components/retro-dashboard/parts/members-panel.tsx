import { h } from '@stencil/core';
import type { WorkspaceMember, WorkspaceRole } from '../../../models/workspaces';
import { initials } from '../../../utils/format';

export interface MembersPanelProps {
  members: WorkspaceMember[];
  canManage: boolean;
  busy: boolean;
  newMemberEmail: string;
  newMemberRole: WorkspaceRole;
  onNewMemberEmailChange: (value: string) => void;
  onNewMemberRoleChange: (role: WorkspaceRole) => void;
  onSubmit: (event: Event) => void;
  onRemoveMember: (member: WorkspaceMember) => void;
}

export function renderMembersPanel({
  members,
  canManage,
  busy,
  newMemberEmail,
  newMemberRole,
  onNewMemberEmailChange,
  onNewMemberRoleChange,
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
            <p class="muted dashboard__hint">
              The person must have signed in once so their account exists.
            </p>
          </form>
        ) : null}
      </div>
    </div>
  );
}
