import { Component, Prop, State, h } from '@stencil/core';
import type { Team } from '../../models/teams';
import type {
  TeamAccessScope,
  Workspace,
  WorkspaceMember,
  WorkspaceRole,
} from '../../models/workspaces';
import { confirmAction } from '../../services/confirm';
import { navigateBack } from '../../services/router';
import { listTeams } from '../../services/teams';
import {
  addWorkspaceMember,
  getWorkspace,
  getWorkspaceMembers,
  removeWorkspaceMember,
} from '../../services/workspaces';
import { describeError, initials } from '../../utils/format';
import { memberAccessLabel } from '../../utils/members';

@Component({
  tag: 'retro-members',
  styleUrl: 'retro-members.css',
  shadow: false,
})
export class RetroMembers {
  @Prop() workspaceId!: string;

  @State() private workspace: Workspace | null = null;

  @State() private teams: Team[] = [];

  @State() private members: WorkspaceMember[] = [];

  @State() private loading = true;

  @State() private membersLoading = false;

  @State() private busy = false;

  @State() private error: string | null = null;

  @State() private actionError: string | null = null;

  @State() private search = '';

  @State() private page = 1;

  @State() private pageSize = 10;

  @State() private totalCount = 0;

  @State() private totalPages = 0;

  @State() private hasPreviousPage = false;

  @State() private hasNextPage = false;

  @State() private newMemberEmail = '';

  @State() private newMemberRole: WorkspaceRole = 'Member';

  @State() private newMemberTeamAccessScope: TeamAccessScope = 'SelectedTeams';

  @State() private newMemberTeamIds: string[] = [];

  @State() private teamDropdownOpen = false;

  private dropdownRoot?: HTMLElement;

  private requestId = 0;

  private searchTimer?: number;

  private readonly handleDocumentClick = (event: MouseEvent): void => {
    if (this.dropdownRoot && !this.dropdownRoot.contains(event.target as Node)) {
      this.teamDropdownOpen = false;
    }
  };

  private readonly handleDocumentKeyDown = (event: KeyboardEvent): void => {
    if (event.key === 'Escape') {
      this.teamDropdownOpen = false;
    }
  };

  async connectedCallback() {
    document.addEventListener('click', this.handleDocumentClick);
    document.addEventListener('keydown', this.handleDocumentKeyDown);
    await this.load();
  }

  disconnectedCallback() {
    document.removeEventListener('click', this.handleDocumentClick);
    document.removeEventListener('keydown', this.handleDocumentKeyDown);
    if (this.searchTimer !== undefined) {
      window.clearTimeout(this.searchTimer);
    }
  }

  private get canManage(): boolean {
    const role = this.workspace?.role;
    return role === 'Owner' || role === 'Admin';
  }

  private get showingStart(): number {
    return this.totalCount === 0 ? 0 : (this.page - 1) * this.pageSize + 1;
  }

  private get showingEnd(): number {
    return Math.min(this.page * this.pageSize, this.totalCount);
  }

  private async load(): Promise<void> {
    this.loading = true;
    this.error = null;
    try {
      const [workspace, teams] = await Promise.all([getWorkspace(this.workspaceId), listTeams()]);
      this.workspace = workspace;
      this.teams = teams.filter((team) => team.workspaceId === this.workspaceId);
      await this.loadMembers(1);
    } catch (error) {
      this.error = describeError(error, 'Could not load workspace members.');
    } finally {
      this.loading = false;
    }
  }

  private async loadMembers(targetPage: number): Promise<void> {
    if (targetPage < 1) {
      return;
    }

    const request = ++this.requestId;
    this.membersLoading = true;
    try {
      const result = await getWorkspaceMembers(this.workspaceId, {
        page: targetPage,
        pageSize: this.pageSize,
        search: this.search,
      });
      if (request !== this.requestId) {
        return;
      }

      this.members = result.items;
      this.page = result.page;
      this.totalCount = result.totalCount;
      this.totalPages = result.totalPages;
      this.hasPreviousPage = result.hasPreviousPage;
      this.hasNextPage = result.hasNextPage;
    } catch (error) {
      if (request !== this.requestId) {
        return;
      }

      this.actionError = describeError(error, 'Could not load workspace members.');
    } finally {
      if (request === this.requestId) {
        this.membersLoading = false;
      }
    }
  }

  private onSearchInput(value: string): void {
    this.search = value;
    if (this.searchTimer !== undefined) {
      window.clearTimeout(this.searchTimer);
    }

    this.searchTimer = window.setTimeout(() => {
      this.searchTimer = undefined;
      void this.loadMembers(1);
    }, 250);
  }

  private onRoleChange(role: WorkspaceRole): void {
    this.newMemberRole = role;
    this.teamDropdownOpen = false;
    if (role === 'Admin') {
      this.newMemberTeamAccessScope = 'AllTeams';
      this.newMemberTeamIds = [];
    } else {
      this.newMemberTeamAccessScope = 'SelectedTeams';
      this.newMemberTeamIds = [];
    }
  }

  private toggleAllTeams(checked: boolean): void {
    this.newMemberTeamAccessScope = checked ? 'AllTeams' : 'SelectedTeams';
    if (checked) {
      this.newMemberTeamIds = [];
    }
  }

  private toggleTeam(teamId: string, checked: boolean): void {
    this.newMemberTeamAccessScope = 'SelectedTeams';
    this.newMemberTeamIds = checked
      ? Array.from(new Set([...this.newMemberTeamIds, teamId]))
      : this.newMemberTeamIds.filter((id) => id !== teamId);
  }

  private teamSelectionLabel(): string {
    if (this.newMemberTeamAccessScope === 'AllTeams') {
      return 'All teams';
    }

    const selected = this.teams.filter((team) => this.newMemberTeamIds.includes(team.id));
    if (selected.length === 0) {
      return 'Select teams';
    }

    if (selected.length === 1) {
      return selected[0].name;
    }

    return `${selected[0].name} +${selected.length - 1} more`;
  }

  private async submitMember(event: Event): Promise<void> {
    event.preventDefault();
    const email = this.newMemberEmail.trim();
    if (!email) {
      return;
    }

    const teamIds = this.newMemberTeamAccessScope === 'SelectedTeams'
      ? this.newMemberTeamIds.filter((teamId) => this.teams.some((team) => team.id === teamId))
      : [];
    if (
      this.newMemberRole === 'Member' &&
      this.newMemberTeamAccessScope === 'SelectedTeams' &&
      teamIds.length === 0
    ) {
      this.actionError = 'Select at least one team or all teams.';
      return;
    }

    this.busy = true;
    this.actionError = null;
    try {
      await addWorkspaceMember(
        this.workspaceId,
        email,
        this.newMemberRole,
        this.newMemberTeamAccessScope,
        teamIds,
      );
      this.newMemberEmail = '';
      this.newMemberTeamIds = [];
      this.newMemberTeamAccessScope = 'SelectedTeams';
      this.teamDropdownOpen = false;
      this.search = '';
      this.workspace = await getWorkspace(this.workspaceId);
      await this.loadMembers(1);
    } catch (error) {
      this.actionError = describeError(error, 'Could not add the member.');
    } finally {
      this.busy = false;
    }
  }

  private async removeMember(member: WorkspaceMember): Promise<void> {
    if (
      !(await confirmAction({
        message: `Remove ${member.displayName} from this workspace?`,
        confirmLabel: 'Remove',
        danger: true,
      }))
    ) {
      return;
    }

    this.busy = true;
    this.actionError = null;
    try {
      await removeWorkspaceMember(this.workspaceId, member.id);
      this.workspace = await getWorkspace(this.workspaceId);
      const nextPage = this.members.length === 1 && this.page > 1 ? this.page - 1 : this.page;
      await this.loadMembers(nextPage);
    } catch (error) {
      this.actionError = describeError(error, 'Could not remove the member.');
    } finally {
      this.busy = false;
    }
  }

  private renderAddMemberPanel() {
    return (
      <section class="panel members-add">
        <div class="panel__header">
          <h2>Add member</h2>
        </div>
        <div class="panel__body">
          <form class="members-form" onSubmit={(event) => void this.submitMember(event)}>
            <div class="field">
              <label class="field__label" htmlFor="member-email">
                Email
              </label>
              <input
                class="input"
                id="member-email"
                type="email"
                required
                placeholder="person@example.com"
                disabled={this.busy}
                value={this.newMemberEmail}
                onInput={(event) => { this.newMemberEmail = (event.target as HTMLInputElement).value; }}
              />
            </div>

            <div class="field">
              <label class="field__label" htmlFor="member-role">
                Role
              </label>
              <select
                class="select"
                id="member-role"
                disabled={this.busy}
                onChange={(event) =>
                  this.onRoleChange((event.target as HTMLSelectElement).value as WorkspaceRole)
                }
              >
                <option value="Member" selected={this.newMemberRole === 'Member'}>
                  Member
                </option>
                <option value="Admin" selected={this.newMemberRole === 'Admin'}>
                  Admin
                </option>
              </select>
            </div>

            {this.newMemberRole === 'Admin' ? (
              <p class="muted members-hint">Admins have access to all teams.</p>
            ) : (
              <div class="field">
                <span class="field__label">Team access</span>
                <div
                  class="team-select"
                  ref={(el) => {
                    this.dropdownRoot = el as HTMLElement;
                  }}
                >
                  <button
                    class="team-select__trigger"
                    type="button"
                    disabled={this.busy}
                    aria-haspopup="true"
                    aria-expanded={this.teamDropdownOpen}
                    onClick={() => { this.teamDropdownOpen = !this.teamDropdownOpen; }}
                  >
                    <span>{this.teamSelectionLabel()}</span>
                    <svg viewBox="0 0 24 24" aria-hidden="true">
                      <path d="M6 9l6 6 6-6" />
                    </svg>
                  </button>
                  {this.teamDropdownOpen ? (
                    <div class="team-select__menu" role="group" aria-label="Team access">
                      <label class="team-select__option">
                        <input
                          type="checkbox"
                          checked={this.newMemberTeamAccessScope === 'AllTeams'}
                          disabled={this.busy}
                          onChange={(event) => this.toggleAllTeams((event.target as HTMLInputElement).checked)}
                        />
                        <span class="team-select__option-body">
                          <strong>All teams</strong>
                          <span class="muted">Includes future teams</span>
                        </span>
                      </label>
                      <div class="team-select__divider" />
                      {this.teams.length === 0 ? (
                        <p class="muted members-hint">No teams exist yet.</p>
                      ) : (
                        this.teams.map((team) => (
                          <label class="team-select__option" key={team.id}>
                            <input
                              type="checkbox"
                              checked={this.newMemberTeamAccessScope === 'SelectedTeams' && this.newMemberTeamIds.includes(team.id)}
                              disabled={this.busy}
                              onChange={(event) => this.toggleTeam(team.id, (event.target as HTMLInputElement).checked)}
                            />
                            <span class="team-select__option-body">
                              <strong>{team.name}</strong>
                            </span>
                          </label>
                        ))
                      )}
                    </div>
                  ) : null}
                </div>
              </div>
            )}

            <p class="muted members-hint">
              The person must have signed in once so their account exists.
            </p>
            <button class="btn btn--primary" type="submit" disabled={this.busy}>
              {this.busy ? 'Adding…' : 'Add member'}
            </button>
          </form>
        </div>
      </section>
    );
  }

  private renderMembersDirectory() {
    return (
      <section class="panel members-directory">
        <div class="panel__header">
          <h2>Workspace members</h2>
          <span class="badge">{this.totalCount}</span>
        </div>
        <div class="panel__body members-directory__body">
          <div class="members-search">
            <label class="visually-hidden" htmlFor="member-search">
              Search members
            </label>
            <input
              class="input"
              id="member-search"
              type="search"
              placeholder="Search by name or email"
              value={this.search}
              onInput={(event) => this.onSearchInput((event.target as HTMLInputElement).value)}
            />
          </div>

          {this.membersLoading ? (
            <p class="muted">
              <span class="spinner" aria-hidden="true"></span> Loading members…
            </p>
          ) : this.members.length === 0 ? (
            <p class="muted members-empty">
              {this.search.trim() ? 'No members match your search.' : 'No members yet.'}
            </p>
          ) : (
            <ul class="member-list">
              {this.members.map((member) => (
                <li class="member-row" key={member.id}>
                  <span class="avatar" aria-hidden="true">
                    {initials(member.displayName)}
                  </span>
                  <div class="member-row__identity">
                    <strong>{member.displayName}</strong>
                    {member.email ? <span class="muted">{member.email}</span> : null}
                    <span class="member-row__access">{memberAccessLabel(member, this.teams)}</span>
                  </div>
                  <span class="badge">{member.role}</span>
                  {this.canManage && member.role !== 'Owner' && !member.isCurrentUser ? (
                    <button
                      class="btn btn--small btn--danger"
                      type="button"
                      disabled={this.busy}
                      onClick={() => void this.removeMember(member)}
                    >
                      Remove
                    </button>
                  ) : null}
                </li>
              ))}
            </ul>
          )}

          {this.totalCount > 0 && (this.totalPages > 1 || this.search.trim() !== '') ? (
            <div class="members-pager">
              <p class="muted members-pager__summary">
                Showing {this.showingStart}–{this.showingEnd} of {this.totalCount} members
              </p>
              {this.totalPages > 1 ? (
                <div class="members-pager__controls">
                  <button
                    class="btn btn--small"
                    type="button"
                    disabled={!this.hasPreviousPage || this.membersLoading}
                    onClick={() => void this.loadMembers(this.page - 1)}
                  >
                    Previous
                  </button>
                  <span class="muted members-pager__position">
                    Page {this.page} of {Math.max(1, this.totalPages)}
                  </span>
                  <button
                    class="btn btn--small"
                    type="button"
                    disabled={!this.hasNextPage || this.membersLoading}
                    onClick={() => void this.loadMembers(this.page + 1)}
                  >
                    Next
                  </button>
                </div>
              ) : null}
            </div>
          ) : null}
        </div>
      </section>
    );
  }

  render() {
    if (this.loading) {
      return (
        <div class="page">
          <p class="muted">
            <span class="spinner" aria-hidden="true"></span> Loading members…
          </p>
        </div>
      );
    }

    if (this.error || !this.workspace) {
      return (
        <div class="page">
          <p class="error-banner" role="alert">
            {this.error ?? 'Workspace not found.'}
          </p>
          <p>
            <button class="btn btn--nav" type="button" onClick={() => navigateBack('/')}>
              ← Back
            </button>
          </p>
        </div>
      );
    }

    const workspace = this.workspace;

    return (
      <div class="page members-page">
        <p class="no-print">
          <button class="btn btn--nav" type="button" onClick={() => navigateBack('/')}>
            ← Back
          </button>
        </p>

        {this.actionError ? (
          <p class="error-banner" role="alert">
            {this.actionError}
          </p>
        ) : null}

        <header class="panel members-header">
          <div>
            <p class="eyebrow">{workspace.name}</p>
            <h1>Members</h1>
            <p class="muted">Manage workspace membership and team access.</p>
          </div>
          <div class="members-header__badges">
            <span class="badge">{workspace.plan} plan</span>
            <span class="badge">{workspace.role}</span>
          </div>
        </header>

        {this.canManage ? (
          <div class="members-layout">
            {this.renderAddMemberPanel()}
            {this.renderMembersDirectory()}
          </div>
        ) : (
          this.renderMembersDirectory()
        )}
      </div>
    );
  }
}
