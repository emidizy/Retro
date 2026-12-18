import { Component, Fragment, State, h } from '@stencil/core';
import type { PlanLimit } from '../../models/plans';
import type { Team } from '../../models/teams';
import type { Workspace, WorkspaceMember } from '../../models/workspaces';
import { listPlans } from '../../services/plans';
import { createTeam, listTeams } from '../../services/teams';
import { confirmAction } from '../../services/confirm';
import { createWorkspace, deleteWorkspace, getWorkspaceMembers, listWorkspaces, updateWorkspace } from '../../services/workspaces';
import { navigate } from '../../services/router';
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

  @State() private plans: PlanLimit[] = [];

  @State() private selectedWorkspaceId: string | null = null;

  @State() private loading = true;

  @State() private busy = false;

  @State() private error: string | null = null;

  @State() private actionError: string | null = null;

  @State() private newWorkspaceName = '';

  @State() private newTeamName = '';

  @State() private editingWorkspaceName = false;

  @State() private workspaceNameInput = '';

  private workspaceNameInputEl?: HTMLInputElement;

  @State() private teamsPage = 1;

  private readonly teamsPageSize = 5;

  @State() private members: WorkspaceMember[] = [];

  @State() private membersPage = 1;

  @State() private membersTotalCount = 0;

  @State() private membersTotalPages = 0;

  @State() private membersHasPreviousPage = false;

  @State() private membersHasNextPage = false;

  @State() private membersLoading = false;

  @State() private membersError: string | null = null;

  private readonly membersPageSize = 5;

  private membersRequestId = 0;

  async connectedCallback() {
    await this.loadAll();
  }

  private get selectedWorkspace(): Workspace | null {
    return this.workspaces.find((workspace) => workspace.id === this.selectedWorkspaceId) ?? null;
  }

  private get workspaceTeams(): Team[] {
    return this.teams
      .filter((team) => team.workspaceId === this.selectedWorkspaceId)
      .sort((a, b) => a.name.localeCompare(b.name));
  }

  private get teamsTotalPages(): number {
    return Math.max(1, Math.ceil(this.workspaceTeams.length / this.teamsPageSize));
  }

  private get teamsCurrentPage(): number {
    return Math.min(this.teamsPage, this.teamsTotalPages);
  }

  private get pagedWorkspaceTeams(): Team[] {
    const start = (this.teamsCurrentPage - 1) * this.teamsPageSize;
    return this.workspaceTeams.slice(start, start + this.teamsPageSize);
  }

  private setTeamsPage(page: number): void {
    this.teamsPage = Math.min(Math.max(1, page), this.teamsTotalPages);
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
      this.teamsPage = 1;
      this.members = [];
      this.membersPage = 1;
      this.membersTotalCount = 0;
      this.membersTotalPages = 0;
      this.membersHasPreviousPage = false;
      this.membersHasNextPage = false;
      if (selected) {
        await this.loadMembers(selected, 1);
      }
    } catch (error) {
      this.error = describeError(error, 'Could not load your workspaces.');
    } finally {
      this.loading = false;
    }
  }

  private async loadMembers(workspaceId: string, targetPage: number): Promise<void> {
    if (targetPage < 1) {
      return;
    }

    const request = ++this.membersRequestId;
    this.membersLoading = true;
    this.membersError = null;
    try {
      const result = await getWorkspaceMembers(workspaceId, {
        page: targetPage,
        pageSize: this.membersPageSize,
      });
      if (request !== this.membersRequestId) {
        return;
      }

      this.members = result.items;
      this.membersPage = result.page;
      this.membersTotalCount = result.totalCount;
      this.membersTotalPages = result.totalPages;
      this.membersHasPreviousPage = result.hasPreviousPage;
      this.membersHasNextPage = result.hasNextPage;
    } catch (error) {
      if (request !== this.membersRequestId) {
        return;
      }

      this.membersError = describeError(error, 'Could not load workspace members.');
    } finally {
      if (request === this.membersRequestId) {
        this.membersLoading = false;
      }
    }
  }

  private selectWorkspace(workspaceId: string): void {
    if (this.selectedWorkspaceId === workspaceId) {
      return;
    }

    this.selectedWorkspaceId = workspaceId;
    this.actionError = null;
    this.editingWorkspaceName = false;
    this.teamsPage = 1;
    this.members = [];
    this.membersPage = 1;
    this.membersTotalCount = 0;
    this.membersTotalPages = 0;
    this.membersHasPreviousPage = false;
    this.membersHasNextPage = false;
    void this.loadMembers(workspaceId, 1);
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

  private startWorkspaceRename(): void {
    const selected = this.selectedWorkspace;
    if (!selected) {
      return;
    }

    this.workspaceNameInput = selected.name;
    this.editingWorkspaceName = true;
    window.requestAnimationFrame(() => {
      this.workspaceNameInputEl?.focus();
      this.workspaceNameInputEl?.select();
    });
  }

  private cancelWorkspaceRename(): void {
    if (this.busy) {
      return;
    }

    this.editingWorkspaceName = false;
    this.workspaceNameInput = this.selectedWorkspace?.name ?? '';
  }

  private async removeWorkspace(): Promise<void> {
    const selected = this.selectedWorkspace;
    if (!selected) {
      return;
    }

    const confirmed = await confirmAction({
      title: 'Delete workspace?',
      message: `Delete "${selected.name}" and all of its teams, retrospectives, and member assignments? This cannot be undone.`,
      confirmLabel: 'Delete workspace',
      cancelLabel: 'Keep workspace',
      danger: true,
    });
    if (!confirmed) {
      return;
    }

    await this.run(async () => {
      await deleteWorkspace(selected.id);
      this.selectedWorkspaceId = null;
      await this.loadAll();
    }, 'Could not delete the workspace.');
  }

  private async submitWorkspaceRename(event: Event): Promise<void> {
    event.preventDefault();
    const selected = this.selectedWorkspace;
    const name = this.workspaceNameInput.trim();
    if (!selected || !name) {
      return;
    }

    await this.run(async () => {
      const updated = await updateWorkspace(selected.id, name);
      this.workspaces = this.workspaces.map((workspace) => (workspace.id === updated.id ? updated : workspace));
      this.teams = this.teams.map((team) =>
        team.workspaceId === updated.id ? { ...team, workspaceName: updated.name } : team,
      );
      this.workspaceNameInput = updated.name;
      this.editingWorkspaceName = false;
    }, 'Could not rename the workspace.');
  }

  private async submitTeam(event: Event): Promise<void> {
    event.preventDefault();
    const name = this.newTeamName.trim();
    if (!name || !this.selectedWorkspaceId) {
      return;
    }

    await this.run(async () => {
      const created = await createTeam(this.selectedWorkspaceId!, name);
      this.newTeamName = '';
      this.teams = await listTeams();
      this.workspaces = await listWorkspaces();
      const index = this.workspaceTeams.findIndex((team) => team.id === created.id);
      this.teamsPage = index >= 0 ? Math.floor(index / this.teamsPageSize) + 1 : 1;
    }, 'Could not create the team.');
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
                this.selectWorkspace(workspaceId);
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
                    planLimit: this.plans.find((plan) => plan.plan === selected.plan) ?? null,
                    accessibleTeamCount: this.workspaceTeams.length,
                    canManage: this.canManage,
                    editingName: this.editingWorkspaceName,
                    nameInput: this.workspaceNameInput,
                    busy: this.busy,
                    nameInputRef: (el) => {
                      this.workspaceNameInputEl = el ?? undefined;
                    },
                    onNameInput: (value) => {
                      this.workspaceNameInput = value;
                    },
                    onStartRename: () => this.startWorkspaceRename(),
                    onCancelRename: () => this.cancelWorkspaceRename(),
                    onSubmitRename: (event) => {
                      void this.submitWorkspaceRename(event);
                    },
                    canDelete: selected.role === 'Owner',
                    onDelete: () => {
                      void this.removeWorkspace();
                    },
                    onManagePlan: () => navigate(`/plans/${selected.id}`),
                  })}

                  {renderTeamsPanel({
                    teams: this.pagedWorkspaceTeams,
                    totalCount: this.workspaceTeams.length,
                    page: this.teamsCurrentPage,
                    pageSize: this.teamsPageSize,
                    totalPages: this.teamsTotalPages,
                    canManage: this.canManage,
                    busy: this.busy,
                    newTeamName: this.newTeamName,
                    onPreviousPage: () => this.setTeamsPage(this.teamsCurrentPage - 1),
                    onNextPage: () => this.setTeamsPage(this.teamsCurrentPage + 1),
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
                    totalCount: this.membersTotalCount,
                    page: this.membersPage,
                    pageSize: this.membersPageSize,
                    totalPages: this.membersTotalPages,
                    hasPreviousPage: this.membersHasPreviousPage,
                    hasNextPage: this.membersHasNextPage,
                    loading: this.membersLoading,
                    error: this.membersError,
                    canManage: this.canManage,
                    onPreviousPage: () => {
                      void this.loadMembers(selected.id, this.membersPage - 1);
                    },
                    onNextPage: () => {
                      void this.loadMembers(selected.id, this.membersPage + 1);
                    },
                    onOpenMembers: () => navigate(`/workspaces/${selected.id}/members`),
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
