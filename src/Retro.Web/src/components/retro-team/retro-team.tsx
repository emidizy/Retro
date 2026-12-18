import { Component, Fragment, Prop, State, h } from '@stencil/core';
import type { PlanLimit } from '../../models/plans';
import type { Retrospective, RetrospectivePage, RetrospectiveStatus, RetrospectiveTemplate } from '../../models/retrospectives';
import type { Team } from '../../models/teams';
import type { WorkspaceRole } from '../../models/workspaces';
import { listPlans } from '../../services/plans';
import { createRetrospective, listRetrospectives } from '../../services/retrospectives';
import { deleteTeam, getTeam, updateTeam } from '../../services/teams';
import { listWorkspaces } from '../../services/workspaces';
import { navigate } from '../../services/router';
import { confirmAction } from '../../services/confirm';
import { describeError, formatDateTime, statusClass, statusLabel, templateLabel } from '../../utils/format';

const HistoryPageSize = 10;
const HistoryStatuses: RetrospectiveStatus[] = ['Draft', 'Collecting', 'IceBreaker', 'Discussing', 'Completed'];

@Component({
  tag: 'retro-team',
  styleUrl: 'retro-team.css',
  shadow: false,
})
export class RetroTeam {
  @Prop() teamId!: string;

  @State() private team: Team | null = null;

  @State() private planLimit: PlanLimit | null = null;

  @State() private retrospectives: Retrospective[] = [];

  @State() private historyPage = 1;

  @State() private historyTotalCount = 0;

  @State() private historyTotalPages = 0;

  @State() private historyHasPrevious = false;

  @State() private historyHasNext = false;

  @State() private historyLoading = false;

  @State() private historySearch = '';

  @State() private historyStatusFilter: RetrospectiveStatus | '' = '';

  @State() private historyFromDate = '';

  @State() private historyToDate = '';

  private historyRequestId = 0;

  private searchTimer?: number;

  @State() private role: WorkspaceRole = 'Member';

  @State() private loading = true;

  @State() private busy = false;

  @State() private error: string | null = null;

  @State() private actionError: string | null = null;

  @State() private renameInput = '';

  @State() private editingName = false;

  private nameInput?: HTMLInputElement;

  @State() private newTitle = '';

  @State() private newTemplate: RetrospectiveTemplate = 'Classic';

  async connectedCallback() {
    this.loading = true;
    this.error = null;
    try {
      const [team, history, workspaces, plans] = await Promise.all([
        getTeam(this.teamId),
        listRetrospectives(this.teamId, { page: 1, pageSize: HistoryPageSize }),
        listWorkspaces(),
        listPlans(),
      ]);
      this.team = team;
      this.planLimit = plans.find((plan) => plan.plan === team.workspacePlan) ?? null;
      this.applyHistory(history);
      this.role = workspaces.find((workspace) => workspace.id === team.workspaceId)?.role ?? 'Member';
      this.renameInput = team.name;
    } catch (error) {
      this.error = describeError(error, 'Could not load the team.');
    } finally {
      this.loading = false;
    }
  }

  disconnectedCallback() {
    if (this.searchTimer !== undefined) {
      window.clearTimeout(this.searchTimer);
    }
  }

  private get canManage(): boolean {
    return this.role === 'Owner' || this.role === 'Admin';
  }

  private get hasHistoryFilters(): boolean {
    return Boolean(this.historySearch.trim() || this.historyStatusFilter || this.historyFromDate || this.historyToDate);
  }

  private get historyStart(): number {
    return this.historyTotalCount === 0 ? 0 : (this.historyPage - 1) * HistoryPageSize + 1;
  }

  private get historyEnd(): number {
    return Math.min(this.historyPage * HistoryPageSize, this.historyTotalCount);
  }

  private applyHistory(history: RetrospectivePage): void {
    this.retrospectives = history.items;
    this.historyPage = history.page;
    this.historyTotalCount = history.totalCount;
    this.historyTotalPages = history.totalPages;
    this.historyHasPrevious = history.hasPreviousPage;
    this.historyHasNext = history.hasNextPage;
  }

  private async loadHistory(page: number): Promise<void> {
    if (page < 1) {
      return;
    }

    const requestId = ++this.historyRequestId;
    this.historyLoading = true;
    this.actionError = null;
    try {
      const history = await listRetrospectives(this.teamId, {
        page,
        pageSize: HistoryPageSize,
        search: this.historySearch,
        status: this.historyStatusFilter,
        from: this.historyFromDate,
        to: this.historyToDate,
      });
      if (requestId !== this.historyRequestId) {
        return;
      }
      this.applyHistory(history);
    } catch (error) {
      if (requestId !== this.historyRequestId) {
        return;
      }
      this.actionError = describeError(error, 'Could not load session history.');
    } finally {
      if (requestId === this.historyRequestId) {
        this.historyLoading = false;
      }
    }
  }

  private cancelSearchTimer(): void {
    if (this.searchTimer !== undefined) {
      window.clearTimeout(this.searchTimer);
      this.searchTimer = undefined;
    }
  }

  private onHistorySearchInput(value: string): void {
    this.historySearch = value;
    this.cancelSearchTimer();
    this.searchTimer = window.setTimeout(() => {
      this.searchTimer = undefined;
      void this.loadHistory(1);
    }, 250);
  }

  private onHistoryStatusFilterChange(value: string): void {
    this.cancelSearchTimer();
    this.historyStatusFilter = value as RetrospectiveStatus | '';
    void this.loadHistory(1);
  }

  private onHistoryFromDateChange(value: string): void {
    this.cancelSearchTimer();
    this.historyFromDate = value;
    void this.loadHistory(1);
  }

  private onHistoryToDateChange(value: string): void {
    this.cancelSearchTimer();
    this.historyToDate = value;
    void this.loadHistory(1);
  }

  private clearHistoryFilters(): void {
    this.cancelSearchTimer();
    this.historySearch = '';
    this.historyStatusFilter = '';
    this.historyFromDate = '';
    this.historyToDate = '';
    void this.loadHistory(1);
  }

  private get allowsNonClassicTemplates(): boolean {
    return this.planLimit?.allowsNonClassicTemplates ?? this.team?.workspacePlan === 'Pro';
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

  private startRename(): void {
    if (!this.team) {
      return;
    }

    this.renameInput = this.team.name;
    this.editingName = true;
    window.requestAnimationFrame(() => {
      this.nameInput?.focus();
      this.nameInput?.select();
    });
  }

  private cancelRename(): void {
    if (this.busy) {
      return;
    }

    this.editingName = false;
    this.renameInput = this.team?.name ?? '';
  }

  private async submitRename(event: Event): Promise<void> {
    event.preventDefault();
    const name = this.renameInput.trim();
    if (!name) {
      return;
    }

    await this.run(async () => {
      this.team = await updateTeam(this.teamId, name);
      this.renameInput = this.team.name;
      this.editingName = false;
    }, 'Could not rename the team.');
  }

  private async removeTeam(): Promise<void> {
    if (
      !this.team ||
      !(await confirmAction({
        message: `Delete "${this.team.name}" and all of its retrospectives?`,
        confirmLabel: 'Delete team',
        danger: true,
      }))
    ) {
      return;
    }

    await this.run(async () => {
      await deleteTeam(this.teamId);
      navigate('/');
    }, 'Could not delete the team.');
  }

  private async submitRetrospective(event: Event): Promise<void> {
    event.preventDefault();
    const title = this.newTitle.trim();
    if (!title) {
      return;
    }

    await this.run(async () => {
      const created = await createRetrospective(this.teamId, title, this.newTemplate);
      this.newTitle = '';
      navigate(`/retrospectives/${created.id}`);
    }, 'Could not create the retrospective.');
  }

  render() {
    if (this.loading) {
      return (
        <div class="page">
          <p class="muted">
            <span class="spinner" aria-hidden="true"></span> Loading team…
          </p>
        </div>
      );
    }

    if (this.error || !this.team) {
      return (
        <div class="page">
          <p class="error-banner" role="alert">
            {this.error ?? 'Team not found.'}
          </p>
          <p>
            <button class="btn" type="button" onClick={() => navigate('/')}>
              Back to workspaces
            </button>
          </p>
        </div>
      );
    }

    return (
      <div class="page team-page">
        <p class="no-print">
          <button class="btn btn--nav" type="button" onClick={() => navigate('/')}>
            ← Workspaces
          </button>
        </p>

        {this.actionError ? (
          <p class="error-banner" role="alert">
            {this.actionError}
          </p>
        ) : null}

        <header class="panel team-header">
          <div class="team-header__main">
            <p class="eyebrow">{this.team.workspaceName}</p>
            <div class="team-name-row">
              {this.editingName ? (
                <form class="team-name-form" onSubmit={(event) => this.submitRename(event)}>
                  <label class="visually-hidden" htmlFor="team-name">
                    Team name
                  </label>
                  <input
                    ref={(el) => (this.nameInput = el as HTMLInputElement)}
                    class="input team-name-input"
                    id="team-name"
                    type="text"
                    maxLength={200}
                    required
                    disabled={this.busy}
                    value={this.renameInput}
                    onInput={(event) => (this.renameInput = (event.target as HTMLInputElement).value)}
                    onKeyDown={(event) => {
                      if (event.key === 'Escape') {
                        event.preventDefault();
                        this.cancelRename();
                      }
                    }}
                  />
                  <button
                    class="team-name-action team-name-action--save"
                    type="submit"
                    disabled={this.busy}
                    aria-label="Save team name"
                    title="Save team name"
                  >
                    <svg viewBox="0 0 24 24" aria-hidden="true">
                      <path d="M5 12.5l4.2 4.2L19 7" />
                    </svg>
                  </button>
                  <button
                    class="team-name-action"
                    type="button"
                    disabled={this.busy}
                    aria-label="Cancel team name edit"
                    title="Cancel"
                    onClick={() => this.cancelRename()}
                  >
                    <svg viewBox="0 0 24 24" aria-hidden="true">
                      <path d="M6 6l12 12M18 6L6 18" />
                    </svg>
                  </button>
                </form>
              ) : (
                <Fragment>
                  <h1>{this.team.name}</h1>
                  {this.canManage ? (
                    <button
                      class="team-name-edit"
                      type="button"
                      disabled={this.busy}
                      aria-label="Edit team name"
                      title="Edit team name"
                      onClick={() => this.startRename()}
                    >
                      <svg viewBox="0 0 24 24" aria-hidden="true">
                        <path d="M4 20h4l10.5-10.5a2.1 2.1 0 0 0-3-3L5 17v3z" />
                        <path d="M13.5 5.5l5 5" />
                      </svg>
                    </button>
                  ) : null}
                </Fragment>
              )}
            </div>
            <div class="team-header__badges">
              <span class={`badge ${this.team.workspacePlan === 'Pro' ? 'badge--plan-pro' : 'badge--plan-free'}`}>
                {this.team.workspacePlan} plan
              </span>
              <span class="badge">{this.role}</span>
            </div>
          </div>

          {this.canManage ? (
            <div class="team-header__manage">
              <button class="btn btn--danger btn--small" type="button" disabled={this.busy} onClick={() => void this.removeTeam()}>
                Delete team
              </button>
            </div>
          ) : null}
        </header>

        <div class="team-layout">
          <section class="panel team-create">
            <div class="panel__header">
              <h2>New retrospective</h2>
            </div>
            <div class="panel__body">
              <form class="team-create__form" onSubmit={(event) => this.submitRetrospective(event)}>
                <div class="field">
                  <label class="field__label" htmlFor="retro-title">
                    Session title
                  </label>
                  <input
                    class="input"
                    id="retro-title"
                    type="text"
                    maxLength={300}
                    required
                    placeholder="Sprint 14 retrospective"
                    disabled={this.busy}
                    value={this.newTitle}
                    onInput={(event) => (this.newTitle = (event.target as HTMLInputElement).value)}
                  />
                </div>
                <div class="field">
                  <label class="field__label" htmlFor="retro-template">
                    Template
                  </label>
                  <select
                    class="select"
                    id="retro-template"
                    disabled={this.busy}
                    onChange={(event) => (this.newTemplate = (event.target as HTMLSelectElement).value as RetrospectiveTemplate)}
                  >
                    <option value="Classic" selected={this.newTemplate === 'Classic'}>
                      Classic
                    </option>
                    <option value="StartStopContinue" disabled={!this.allowsNonClassicTemplates} selected={this.newTemplate === 'StartStopContinue'}>
                      Start / Stop / Continue {this.allowsNonClassicTemplates ? '' : '(Pro)'}
                    </option>
                    <option value="FourLs" disabled={!this.allowsNonClassicTemplates} selected={this.newTemplate === 'FourLs'}>
                      Four Ls {this.allowsNonClassicTemplates ? '' : '(Pro)'}
                    </option>
                  </select>
                  {!this.allowsNonClassicTemplates ? (
                    <p class="muted team-create__hint">
                      The {this.team.workspacePlan} plan includes the Classic template. Switch the workspace to Pro for more.
                    </p>
                  ) : null}
                </div>
                <button class="btn btn--primary" type="submit" disabled={this.busy}>
                  Create retrospective
                </button>
              </form>
            </div>
          </section>

          <section class="panel team-history">
            <div class="panel__header">
              <h2>Session history</h2>
              <span class="badge">{this.historyTotalCount}</span>
            </div>
            <div
              class={{ 'panel__body': true, 'team-history__body--loading': this.historyLoading }}
              aria-busy={this.historyLoading ? 'true' : 'false'}
            >
              <div class="history-filters">
                <div class="history-filters__search">
                  <label class="visually-hidden" htmlFor="history-search">
                    Search sessions
                  </label>
                  <input
                    class="input"
                    id="history-search"
                    type="search"
                    placeholder="Search session titles…"
                    value={this.historySearch}
                    onInput={(event) => this.onHistorySearchInput((event.target as HTMLInputElement).value)}
                  />
                </div>
                <select
                  class="select"
                  aria-label="Filter by status"
                  onChange={(event) => this.onHistoryStatusFilterChange((event.target as HTMLSelectElement).value)}
                >
                  <option value="" selected={this.historyStatusFilter === ''}>
                    All statuses
                  </option>
                  {HistoryStatuses.map((status) => (
                    <option value={status} selected={this.historyStatusFilter === status}>
                      {statusLabel(status)}
                    </option>
                  ))}
                </select>
                <div class="history-filters__dates" role="group" aria-label="Filter by date">
                  <label class="history-filters__date">
                    <span class="history-filters__date-label">From</span>
                    <input
                      class="input"
                      type="date"
                      aria-label="From date"
                      value={this.historyFromDate}
                      max={this.historyToDate || undefined}
                      onChange={(event) => this.onHistoryFromDateChange((event.target as HTMLInputElement).value)}
                    />
                  </label>
                  <label class="history-filters__date">
                    <span class="history-filters__date-label">To</span>
                    <input
                      class="input"
                      type="date"
                      aria-label="To date"
                      value={this.historyToDate}
                      min={this.historyFromDate || undefined}
                      onChange={(event) => this.onHistoryToDateChange((event.target as HTMLInputElement).value)}
                    />
                  </label>
                </div>
                {this.hasHistoryFilters ? (
                  <button
                    class="history-filters__clear"
                    type="button"
                    aria-label="Clear filters"
                    title="Clear filters"
                    onClick={() => this.clearHistoryFilters()}
                  >
                    <svg viewBox="0 0 24 24" aria-hidden="true">
                      <path d="M6 6l12 12M18 6L6 18" />
                    </svg>
                  </button>
                ) : null}
              </div>

              {this.retrospectives.length === 0 ? (
                <p class="empty-state">
                  {this.historyLoading
                    ? 'Loading session history…'
                    : this.hasHistoryFilters
                      ? 'No sessions match your search and filters.'
                      : 'No retrospectives yet. Create the first session on the left.'}
                </p>
              ) : (
                <Fragment>
                  <ul class="retro-list">
                    {this.retrospectives.map((retro) => (
                      <li class="retro-row" key={retro.id}>
                        <div class="retro-row__main">
                          <div class="retro-row__title">
                            <h3>{retro.title}</h3>
                            <span class={statusClass(retro.status)}>{statusLabel(retro.status)}</span>
                          </div>
                          <p class="muted retro-row__meta">
                            {templateLabel(retro.templateType)} · Facilitated by {retro.facilitatorDisplayName} ·{' '}
                            {formatDateTime(retro.createdAt)}
                          </p>
                          <p class="muted retro-row__meta">
                            {retro.participantCount} participants · {retro.feedbackCount} feedback items
                            {retro.status === 'Discussing' && retro.isFeedbackLocked ? ' · submissions locked' : ''}
                          </p>
                        </div>
                        <div class="retro-row__actions">
                          <button class="btn btn--small" type="button" onClick={() => navigate(`/retrospectives/${retro.id}`)}>
                            Open board
                          </button>
                          {retro.status === 'Completed' ? (
                            <button
                              class="btn btn--small btn--primary"
                              type="button"
                              onClick={() => navigate(`/retrospectives/${retro.id}/summary`)}
                            >
                              Summary
                            </button>
                          ) : null}
                        </div>
                      </li>
                    ))}
                  </ul>

                  {this.historyTotalPages > 1 || this.hasHistoryFilters ? (
                    <div class="history-pager">
                      <p class="muted history-pager__summary">
                        Showing {this.historyStart}–{this.historyEnd} of {this.historyTotalCount}{' '}
                        {this.hasHistoryFilters ? 'matching sessions' : 'sessions'}
                      </p>
                      {this.historyTotalPages > 1 ? (
                        <div class="history-pager__controls">
                          <button
                            class="btn btn--small"
                            type="button"
                            disabled={this.historyLoading || !this.historyHasPrevious}
                            onClick={() => void this.loadHistory(this.historyPage - 1)}
                          >
                            Previous
                          </button>
                          <span class="muted history-pager__position" aria-live="polite">
                            Page {this.historyPage} of {this.historyTotalPages}
                          </span>
                          <button
                            class="btn btn--small"
                            type="button"
                            disabled={this.historyLoading || !this.historyHasNext}
                            onClick={() => void this.loadHistory(this.historyPage + 1)}
                          >
                            Next
                          </button>
                        </div>
                      ) : null}
                    </div>
                  ) : null}
                </Fragment>
              )}
            </div>
          </section>
        </div>
      </div>
    );
  }
}
