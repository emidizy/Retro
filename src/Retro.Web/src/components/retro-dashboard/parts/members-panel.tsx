import { h } from '@stencil/core';
import type { Team } from '../../../models/teams';
import type { WorkspaceMember } from '../../../models/workspaces';
import { initials } from '../../../utils/format';
import { memberAccessLabel } from '../../../utils/members';

export interface MembersPanelProps {
  members: WorkspaceMember[];
  teams: Team[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
  loading: boolean;
  error: string | null;
  canManage: boolean;
  onPreviousPage: () => void;
  onNextPage: () => void;
  onOpenMembers: () => void;
}

export function renderMembersPanel({
  members,
  teams,
  totalCount,
  page,
  pageSize,
  totalPages,
  hasPreviousPage,
  hasNextPage,
  loading,
  error,
  canManage,
  onPreviousPage,
  onNextPage,
  onOpenMembers,
}: MembersPanelProps) {
  const showingStart = totalCount === 0 ? 0 : (page - 1) * pageSize + 1;
  const showingEnd = Math.min(page * pageSize, totalCount);

  return (
    <div class="panel">
      <div class="panel__header">
        <h2>Members</h2>
        <div class="members-panel__actions">
          <span class="badge">{totalCount}</span>
          {canManage ? (
            <button class="btn btn--small" type="button" onClick={onOpenMembers}>
              Manage members
            </button>
          ) : null}
        </div>
      </div>
      <div class="panel__body members-panel__body">
        {error ? (
          <p class="error-banner" role="alert">
            {error}
          </p>
        ) : null}

        {loading ? (
          <p class="muted">
            <span class="spinner" aria-hidden="true"></span> Loading members…
          </p>
        ) : members.length === 0 ? (
          <p class="empty-state">No members yet.</p>
        ) : (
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
              </li>
            ))}
          </ul>
        )}

        {totalCount > 0 ? (
          <div class="members-panel__pager">
            <p class="muted members-panel__pager-summary">
              Showing {showingStart}–{showingEnd} of {totalCount} members
            </p>
            {totalPages > 1 ? (
              <div class="members-panel__pager-controls">
                <button
                  class="btn btn--small"
                  type="button"
                  disabled={!hasPreviousPage || loading}
                  onClick={onPreviousPage}
                >
                  Previous
                </button>
                <span class="muted members-panel__pager-position">
                  Page {page} of {totalPages}
                </span>
                <button
                  class="btn btn--small"
                  type="button"
                  disabled={!hasNextPage || loading}
                  onClick={onNextPage}
                >
                  Next
                </button>
              </div>
            ) : null}
          </div>
        ) : null}
      </div>
    </div>
  );
}
