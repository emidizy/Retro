import { Component, Fragment, State, h } from '@stencil/core';
import type { PlanLimit } from '../../models/plans';
import type { Team } from '../../models/teams';
import type { TeamAccessScope, Workspace, WorkspaceMember, WorkspaceRole } from '../../models/workspaces';
import { listPlans } from '../../services/plans';
import { createTeam, listTeams } from '../../services/teams';
import {
  addWorkspaceMember,
  createWorkspace,
  getWorkspaceMembers,
  listWorkspaces,
  removeWorkspaceMember,
} from '../../services/workspaces';
import { navigate } from '../../services/router';
import { confirmAction } from '../../services/confirm';
import { describeError } from '../../utils/format';
import { renderMembersPanel } from './parts/members-panel';
import { renderTeamsPanel } from './parts/teams-panel';
import { renderWorkspaceSummary } from './parts/workspace-summary';
import { renderWorkspacesPanel } from './parts/workspaces-panel';

@Component({
  tag: 'retro-dashboard',
  styleUrl: 'retro-dashboard.css',
  shadow: false,
})
export class RetroDashboard {
  @State() private workspaces: Workspace[] = [];

  @State() private teams: Team[] = [];

  @State() private members: WorkspaceMember[] = [];

  @State() private plans: PlanLimit[] = [];

  @State() private selectedWorkspaceId: string | null = null;

  @State() private loading = true;

  @State() private busy = false;

  @State() private error: string | null = null;

  @State() private actionError: string | null = null;

  @State() private newWorkspaceName = '';

  @State() private newTeamName = '';

  @State() private newMemberEmail = '';

  @State() private newMemberRole: WorkspaceRole = 'Member';

  @State() private newMemberTeamAccessScope: TeamAccessScope = 'SelectedTeams';

  @State() private newMemberTeamIds: string[] = [];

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
      const [workspaces, teams, plans] = await Promise.all([listWorkspaces(), listTeams(), listPlans()]);
      this.workspaces = workspaces;
      this.teams = teams;
      this.plans = plans;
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
    this.newMemberTeamIds = [];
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

    const teamIds = this.newMemberTeamAccessScope === 'SelectedTeams'
      ? this.newMemberTeamIds.filter((teamId) => this.workspaceTeams.some((team) => team.id === teamId))
      : [];
    if (
      this.newMemberRole === 'Member' &&
      this.newMemberTeamAccessScope === 'SelectedTeams' &&
      teamIds.length === 0
    ) {
      this.actionError = 'Select at least one team or all teams.';
      return;
    }

    await this.run(async () => {
      await addWorkspaceMember(
        this.selectedWorkspaceId!,
        email,
        this.newMemberRole,
        this.newMemberTeamAccessScope,
        teamIds,
      );
      this.newMemberEmail = '';
      this.newMemberTeamIds = [];
      this.members = await getWorkspaceMembers(this.selectedWorkspaceId!);
      this.workspaces = await listWorkspaces();
    }, 'Could not add the member.');
  }

  private async removeMember(member: WorkspaceMember): Promise<void> {
    if (
      !this.selectedWorkspaceId ||
      !(await confirmAction({
        message: `Remove ${member.displayName} from this workspace?`,
        confirmLabel: 'Remove',
        danger: true,
      }))
    ) {
      return;
    }

    await this.run(async () => {
      await removeWorkspaceMember(this.selectedWorkspaceId!, member.id);
      this.members = await getWorkspaceMembers(this.selectedWorkspaceId!);
      this.workspaces = await listWorkspaces();
    }, 'Could not remove the member.');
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
            {renderWorkspacesPanel({
              workspaces: this.workspaces,
              selectedWorkspaceId: this.selectedWorkspaceId,
              freePlan: this.plans.find((plan) => plan.plan === 'Free') ?? null,
              busy: this.busy,
              newWorkspaceName: this.newWorkspaceName,
              onSelectWorkspace: (workspaceId) => {
                void this.selectWorkspace(workspaceId);
              },
              onNewWorkspaceNameChange: (value) => {
                this.newWorkspaceName = value;
              },
              onSubmit: (event) => {
                void this.submitWorkspace(event);
              },
            })}

            <section class="dashboard__detail">
              {this.actionError ? (
                <p class="error-banner" role="alert">
                  {this.actionError}
                </p>
              ) : null}

              {!selected ? (
                <div class="empty-state">Create a workspace to get started.</div>
              ) : (
                <Fragment>
                  {renderWorkspaceSummary({
                    selected,
                    onManagePlan: () => navigate(`/plans/${selected.id}`),
                  })}

                  {renderTeamsPanel({
                    teams: this.workspaceTeams,
                    canManage: this.canManage,
                    busy: this.busy,
                    newTeamName: this.newTeamName,
                    onNewTeamNameChange: (value) => {
                      this.newTeamName = value;
                    },
                    onSubmit: (event) => {
                      void this.submitTeam(event);
                    },
                    onOpenTeam: (teamId) => navigate(`/teams/${teamId}`),
                  })}

                  {renderMembersPanel({
                    members: this.members,
                    teams: this.workspaceTeams,
                    canManage: this.canManage,
                    busy: this.busy,
                    newMemberEmail: this.newMemberEmail,
                    newMemberRole: this.newMemberRole,
                    newMemberTeamAccessScope: this.newMemberTeamAccessScope,
                    newMemberTeamIds: this.newMemberTeamIds,
                    onNewMemberEmailChange: (value) => {
                      this.newMemberEmail = value;
                    },
                    onNewMemberRoleChange: (role) => {
                      this.newMemberRole = role;
                      if (role === 'Admin') {
                        this.newMemberTeamAccessScope = 'AllTeams';
                      }
                    },
                    onNewMemberTeamAccessScopeChange: (scope) => {
                      this.newMemberTeamAccessScope = scope;
                      if (scope === 'AllTeams') {
                        this.newMemberTeamIds = [];
                      }
                    },
                    onToggleNewMemberTeam: (teamId, selected) => {
                      this.newMemberTeamIds = selected
                        ? [...this.newMemberTeamIds, teamId]
                        : this.newMemberTeamIds.filter((id) => id !== teamId);
                    },
                    onSubmit: (event) => {
                      void this.submitMember(event);
                    },
                    onRemoveMember: (member) => {
                      void this.removeMember(member);
                    },
                  })}
                </Fragment>
              )}
            </section>
          </div>
        )}
      </div>
    );
  }
}
