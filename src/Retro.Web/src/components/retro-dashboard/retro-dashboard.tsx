import { Component, Fragment, State, h } from '@stencil/core';
import { Team, Workspace, WorkspaceMember, WorkspaceRole } from '../../models/types';
import {
  addWorkspaceMember,
  createTeam,
  createWorkspace,
  getWorkspaceMembers,
  listTeams,
  listWorkspaces,
  removeWorkspaceMember,
  updateWorkspacePlan,
} from '../../services/retro';
import { navigate } from '../../services/router';
import { describeError, formatDate, initials } from '../../utils/format';

@Component({
  tag: 'retro-dashboard',
  styleUrl: 'retro-dashboard.css',
  shadow: false,
})
export class RetroDashboard {
  @State() private workspaces: Workspace[] = [];

  @State() private teams: Team[] = [];

  @State() private members: WorkspaceMember[] = [];

  @State() private selectedWorkspaceId: string | null = null;

  @State() private loading = true;

  @State() private busy = false;

  @State() private error: string | null = null;

  @State() private actionError: string | null = null;

  @State() private newWorkspaceName = '';

  @State() private newTeamName = '';

  @State() private newMemberEmail = '';

  @State() private newMemberRole: WorkspaceRole = 'Member';

  async connectedCallback() {
    await this.loadAll();
  }

  private get selectedWorkspace(): Workspace | null {
    return this.workspaces.find((workspace) => workspace.id === this.selectedWorkspaceId) ?? null;
  }

  private get workspaceTeams(): Team[] {
    return this.teams.filter((team) => team.workspaceId === this.selectedWorkspaceId);
  }

  private get canManage(): boolean {
    const role = this.selectedWorkspace?.role;
    return role === 'Owner' || role === 'Admin';
  }

  private async loadAll(): Promise<void> {
    this.loading = true;
    this.error = null;
    try {
      const [workspaces, teams] = await Promise.all([listWorkspaces(), listTeams()]);
      this.workspaces = workspaces;
      this.teams = teams;
      const selected = this.selectedWorkspaceId && workspaces.some((w) => w.id === this.selectedWorkspaceId)
        ? this.selectedWorkspaceId
        : workspaces[0]?.id ?? null;
      this.selectedWorkspaceId = selected;
      this.members = selected ? await getWorkspaceMembers(selected) : [];
    } catch (error) {
      this.error = describeError(error, 'Could not load your workspaces.');
    } finally {
      this.loading = false;
    }
  }

  private async selectWorkspace(workspaceId: string): Promise<void> {
    this.selectedWorkspaceId = workspaceId;
    this.actionError = null;
    try {
      this.members = await getWorkspaceMembers(workspaceId);
    } catch (error) {
      this.members = [];
      this.actionError = describeError(error, 'Could not load workspace members.');
    }
  }

  private async run(action: () => Promise<void>, fallback: string): Promise<void> {
    this.busy = true;
    this.actionError = null;
    try {
      await action();
    } catch (error) {
      this.actionError = describeError(error, fallback);
    } finally {
      this.busy = false;
    }
  }

  private async submitWorkspace(event: Event): Promise<void> {
    event.preventDefault();
    const name = this.newWorkspaceName.trim();
    if (!name) {
      return;
    }

    await this.run(async () => {
      const created = await createWorkspace(name);
      this.newWorkspaceName = '';
      this.selectedWorkspaceId = created.id;
      await this.loadAll();
    }, 'Could not create the workspace.');
  }

  private async submitTeam(event: Event): Promise<void> {
    event.preventDefault();
    const name = this.newTeamName.trim();
    if (!name || !this.selectedWorkspaceId) {
      return;
    }

    await this.run(async () => {
      await createTeam(this.selectedWorkspaceId!, name);
      this.newTeamName = '';
      this.teams = await listTeams();
      this.workspaces = await listWorkspaces();
    }, 'Could not create the team.');
  }

  private async submitMember(event: Event): Promise<void> {
    event.preventDefault();
    const email = this.newMemberEmail.trim();
    if (!email || !this.selectedWorkspaceId) {
      return;
    }

    await this.run(async () => {
      await addWorkspaceMember(this.selectedWorkspaceId!, email, this.newMemberRole);
      this.newMemberEmail = '';
      this.members = await getWorkspaceMembers(this.selectedWorkspaceId!);
      this.workspaces = await listWorkspaces();
    }, 'Could not add the member.');
  }

  private async removeMember(member: WorkspaceMember): Promise<void> {
    if (!this.selectedWorkspaceId || !window.confirm(`Remove ${member.displayName} from this workspace?`)) {
      return;
    }

    await this.run(async () => {
      await removeWorkspaceMember(this.selectedWorkspaceId!, member.id);
      this.members = await getWorkspaceMembers(this.selectedWorkspaceId!);
      this.workspaces = await listWorkspaces();
    }, 'Could not remove the member.');
  }

  private async togglePlan(): Promise<void> {
    const workspace = this.selectedWorkspace;
    if (!workspace) {
      return;
    }

    const nextPlan = workspace.plan === 'Free' ? 'Pro' : 'Free';
    await this.run(async () => {
      await updateWorkspacePlan(workspace.id, nextPlan);
      this.workspaces = await listWorkspaces();
    }, 'Could not change the plan.');
  }

  render() {
    const selected = this.selectedWorkspace;

    return (
      <div class="page dashboard">
        <header class="dashboard__head">
          <div>
            <p class="eyebrow">Workspaces</p>
            <h1>Your teams</h1>
            <p class="muted">Set up a workspace, create a team, and start a retrospective from the team page.</p>
          </div>
        </header>

        {this.error ? (
          <p class="error-banner" role="alert">
            {this.error}
          </p>
        ) : null}

        {this.loading ? (
          <p class="muted">
            <span class="spinner" aria-hidden="true"></span> Loading workspaces…
          </p>
        ) : (
          <div class="dashboard__grid">
            <aside class="panel dashboard__workspaces">
              <div class="panel__header">
                <h2>Workspaces</h2>
                <span class="badge">{this.workspaces.length}</span>
              </div>
              <div class="panel__body">
                {this.workspaces.length === 0 ? (
                  <p class="empty-state">No workspaces yet.</p>
                ) : (
                  <ul class="workspace-list">
                    {this.workspaces.map((workspace) => (
                      <li key={workspace.id}>
                        <button
                          type="button"
                          class={{
                            'workspace-item': true,
                            'workspace-item--active': workspace.id === this.selectedWorkspaceId,
                          }}
                          onClick={() => void this.selectWorkspace(workspace.id)}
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

                <form class="dashboard__form" onSubmit={(event) => this.submitWorkspace(event)}>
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
                      disabled={this.busy}
                      value={this.newWorkspaceName}
                      onInput={(event) => (this.newWorkspaceName = (event.target as HTMLInputElement).value)}
                    />
                    <button class="btn btn--primary" type="submit" disabled={this.busy}>
                      Add
                    </button>
                  </div>
                  <p class="muted dashboard__hint">Free includes one workspace, one team and up to 8 members.</p>
                </form>
              </div>
            </aside>

            <section class="dashboard__detail">
              {this.actionError ? (
                <p class="error-banner" role="alert">
                  {this.actionError}
                </p>
              ) : null}

              {!selected ? (
                <div class="empty-state">Create a workspace to get started.</div>
              ) : (
                <>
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
                        <button class="btn" type="button" disabled={this.busy} onClick={() => void this.togglePlan()}>
                          {selected.plan === 'Free' ? 'Switch to Pro (manual)' : 'Switch to Free (manual)'}
                        </button>
                      ) : (
                        <span class="muted">Only the owner can change the plan.</span>
                      )}
                    </div>
                  </div>

                  <div class="panel">
                    <div class="panel__header">
                      <h2>Teams</h2>
                      <span class="badge">{this.workspaceTeams.length}</span>
                    </div>
                    <div class="panel__body">
                      {this.workspaceTeams.length === 0 ? (
                        <p class="empty-state">No teams yet. Create one to start running retrospectives.</p>
                      ) : (
                        <ul class="team-list">
                          {this.workspaceTeams.map((team) => (
                            <li class="team-row" key={team.id}>
                              <div>
                                <strong>{team.name}</strong>
                                <p class="muted">{team.workspaceName}</p>
                              </div>
                              <button
                                class="btn btn--small"
                                type="button"
                                onClick={() => navigate(`/teams/${team.id}`)}
                              >
                                Open team
                              </button>
                            </li>
                          ))}
                        </ul>
                      )}

                      {this.canManage ? (
                        <form class="dashboard__form" onSubmit={(event) => this.submitTeam(event)}>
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
                              disabled={this.busy}
                              value={this.newTeamName}
                              onInput={(event) => (this.newTeamName = (event.target as HTMLInputElement).value)}
                            />
                            <button class="btn btn--primary" type="submit" disabled={this.busy}>
                              Create team
                            </button>
                          </div>
                        </form>
                      ) : (
                        <p class="notice">Only workspace owners and admins can create teams.</p>
                      )}
                    </div>
                  </div>

                  <div class="panel">
                    <div class="panel__header">
                      <h2>Members</h2>
                      <span class="badge">{this.members.length}</span>
                    </div>
                    <div class="panel__body">
                      <ul class="member-list">
                        {this.members.map((member) => (
                          <li class="member-row" key={member.id}>
                            <span class="avatar" aria-hidden="true">
                              {initials(member.displayName)}
                            </span>
                            <div class="member-row__identity">
                              <strong>{member.displayName}</strong>
                              {member.email ? <span class="muted">{member.email}</span> : null}
                            </div>
                            <span class="badge">{member.role}</span>
                            {this.canManage && member.role !== 'Owner' ? (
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

                      {this.canManage ? (
                        <form class="dashboard__form" onSubmit={(event) => this.submitMember(event)}>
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
                              disabled={this.busy}
                              value={this.newMemberEmail}
                              onInput={(event) => (this.newMemberEmail = (event.target as HTMLInputElement).value)}
                            />
                            <select
                              class="select"
                              aria-label="Member role"
                              disabled={this.busy}
                              onChange={(event) => (this.newMemberRole = (event.target as HTMLSelectElement).value as WorkspaceRole)}
                            >
                              <option value="Member" selected={this.newMemberRole === 'Member'}>
                                Member
                              </option>
                              <option value="Admin" selected={this.newMemberRole === 'Admin'}>
                                Admin
                              </option>
                            </select>
                            <button class="btn btn--primary" type="submit" disabled={this.busy}>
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
                </>
              )}
            </section>
          </div>
        )}
      </div>
    );
  }
}
