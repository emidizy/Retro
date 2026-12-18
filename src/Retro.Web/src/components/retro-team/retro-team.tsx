import { Component, Prop, State, h } from '@stencil/core';
import type { Retrospective, RetrospectiveTemplate } from '../../models/retrospectives';
import type { Team } from '../../models/teams';
import type { WorkspaceRole } from '../../models/workspaces';
import { createRetrospective, listRetrospectives } from '../../services/retrospectives';
import { deleteTeam, getTeam, updateTeam } from '../../services/teams';
import { listWorkspaces } from '../../services/workspaces';
import { navigate } from '../../services/router';
import { confirmAction } from '../../services/confirm';
import { describeError, formatDateTime, statusClass, statusLabel, templateLabel } from '../../utils/format';

@Component({
  tag: 'retro-team',
  styleUrl: 'retro-team.css',
  shadow: false,
})
export class RetroTeam {
  @Prop() teamId!: string;

  @State() private team: Team | null = null;

  @State() private retrospectives: Retrospective[] = [];

  @State() private role: WorkspaceRole = 'Member';

  @State() private loading = true;

  @State() private busy = false;

  @State() private error: string | null = null;

  @State() private actionError: string | null = null;

  @State() private renameInput = '';

  @State() private newTitle = '';

  @State() private newTemplate: RetrospectiveTemplate = 'Classic';

  async connectedCallback() {
    this.loading = true;
    this.error = null;
    try {
      const [team, retrospectives, workspaces] = await Promise.all([
        getTeam(this.teamId),
        listRetrospectives(this.teamId),
        listWorkspaces(),
      ]);
      this.team = team;
      this.retrospectives = retrospectives;
      this.role = workspaces.find((workspace) => workspace.id === team.workspaceId)?.role ?? 'Member';
      this.renameInput = team.name;
    } catch (error) {
      this.error = describeError(error, 'Could not load the team.');
    } finally {
      this.loading = false;
    }
  }

  private get canManage(): boolean {
    return this.role === 'Owner' || this.role === 'Admin';
  }

  private get isPro(): boolean {
    return this.team?.workspacePlan === 'Pro';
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

  private async submitRename(event: Event): Promise<void> {
    event.preventDefault();
    const name = this.renameInput.trim();
    if (!name) {
      return;
    }

    await this.run(async () => {
      this.team = await updateTeam(this.teamId, name);
      this.renameInput = this.team.name;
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
          <button class="btn btn--ghost btn--small" type="button" onClick={() => navigate('/')}>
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
            <h1>{this.team.name}</h1>
            <div class="team-header__badges">
              <span class={`badge ${this.team.workspacePlan === 'Pro' ? 'badge--plan-pro' : 'badge--plan-free'}`}>
                {this.team.workspacePlan} plan
              </span>
              <span class="badge">{this.role}</span>
            </div>
          </div>

          {this.canManage ? (
            <div class="team-header__manage">
              <form class="inline-form" onSubmit={(event) => this.submitRename(event)}>
                <label class="visually-hidden" htmlFor="team-name">
                  Team name
                </label>
                <input
                  class="input"
                  id="team-name"
                  type="text"
                  maxLength={200}
                  required
                  disabled={this.busy}
                  value={this.renameInput}
                  onInput={(event) => (this.renameInput = (event.target as HTMLInputElement).value)}
                />
                <button class="btn" type="submit" disabled={this.busy}>
                  Rename
                </button>
              </form>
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
                    <option value="StartStopContinue" disabled={!this.isPro} selected={this.newTemplate === 'StartStopContinue'}>
                      Start / Stop / Continue {this.isPro ? '' : '(Pro)'}
                    </option>
                    <option value="FourLs" disabled={!this.isPro} selected={this.newTemplate === 'FourLs'}>
                      Four Ls {this.isPro ? '' : '(Pro)'}
                    </option>
                  </select>
                  {!this.isPro ? (
                    <p class="muted team-create__hint">
                      The Free plan includes the Classic template. Switch the workspace to Pro for more.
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
              <span class="badge">{this.retrospectives.length}</span>
            </div>
            <div class="panel__body">
              {this.retrospectives.length === 0 ? (
                <p class="empty-state">No retrospectives yet. Create the first session on the left.</p>
              ) : (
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
              )}
            </div>
          </section>
        </div>
      </div>
    );
  }
}
