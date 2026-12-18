import { Component, Fragment, Prop, State, h } from '@stencil/core';
import type { FeedbackSummaryItem, RetrospectiveSummary, SummaryShareOptions } from '../../models/summaries';
import {
  downloadCsv,
  downloadMarkdown,
  getSummary,
  getSummaryShareOptions,
  shareSummary,
} from '../../services/summaries';
import { getRetroSession, getToken } from '../../services/session';
import { navigate } from '../../services/router';
import { actionStatusLabel, columnAccent, describeError, formatDate, templateLabel } from '../../utils/format';

@Component({
  tag: 'retro-summary',
  styleUrl: 'retro-summary.css',
  shadow: false,
})
export class RetroSummary {
  @Prop() retrospectiveId!: string;

  @State() private summary: RetrospectiveSummary | null = null;

  @State() private loading = true;

  @State() private busy = false;

  @State() private error: string | null = null;

  @State() private actionError: string | null = null;

  @State() private shareOptions: SummaryShareOptions | null = null;

  @State() private shareDialogOpen = false;

  @State() private exportDialogOpen = false;

  @State() private exportFormat: 'markdown' | 'csv' | 'print' = 'markdown';

  private readonly handleDocumentKeyDown = (event: KeyboardEvent): void => {
    if (event.key === 'Escape') {
      this.shareDialogOpen = false;
      this.exportDialogOpen = false;
    }
  };

  async connectedCallback() {
    document.addEventListener('keydown', this.handleDocumentKeyDown);
    this.loading = true;
    this.error = null;
    try {
      this.summary = await getSummary(this.retrospectiveId, this.resolveToken());
      await this.loadShareOptions();
    } catch (error) {
      this.error = describeError(error, 'Could not load the summary.');
    } finally {
      this.loading = false;
    }
  }

  disconnectedCallback() {
    document.removeEventListener('keydown', this.handleDocumentKeyDown);
  }

  private async loadShareOptions(): Promise<void> {
    try {
      this.shareOptions = await getSummaryShareOptions(this.retrospectiveId, this.resolveToken());
    } catch {
      this.shareOptions = null;
    }
  }

  private get allTeamsShared(): boolean {
    const options = this.shareOptions;
    return !!options && options.teams.length > 0 && options.teams.every((team) => team.isShared);
  }

  private openShareDialog(): void {
    this.exportDialogOpen = false;
    this.actionError = null;
    this.shareDialogOpen = true;
  }

  private closeShareDialog(): void {
    this.shareDialogOpen = false;
  }

  private openExportDialog(): void {
    this.shareDialogOpen = false;
    this.exportFormat = 'markdown';
    this.actionError = null;
    this.exportDialogOpen = true;
  }

  private closeExportDialog(): void {
    if (!this.busy) {
      this.exportDialogOpen = false;
    }
  }

  private async runExport(): Promise<void> {
    const format = this.exportFormat;
    this.exportDialogOpen = false;
    if (format === 'print') {
      window.print();
      return;
    }

    await this.download(format);
  }

  private async updateSharing(allTeams: boolean, teamIds: string[]): Promise<void> {
    if (this.busy) {
      return;
    }

    this.busy = true;
    this.actionError = null;
    try {
      this.shareOptions = await shareSummary(
        this.retrospectiveId,
        { allTeams, teamIds },
        this.resolveToken(),
      );
    } catch (error) {
      this.actionError = describeError(error, 'Could not update summary sharing.');
    } finally {
      this.busy = false;
    }
  }

  private async toggleShareAllTeams(checked: boolean): Promise<void> {
    await this.updateSharing(checked, []);
  }

  private async toggleShareTeam(teamId: string, checked: boolean): Promise<void> {
    const options = this.shareOptions;
    if (!options) {
      return;
    }

    const selected = options.teams.filter((team) => team.isShared).map((team) => team.id);
    const nextIds = checked
      ? Array.from(new Set([...selected, teamId]))
      : selected.filter((id) => id !== teamId);
    await this.updateSharing(false, nextIds);
  }

  private resolveToken(): string | undefined {
    return getRetroSession(this.retrospectiveId)?.token ?? getToken() ?? undefined;
  }

  private async download(kind: 'markdown' | 'csv'): Promise<void> {
    this.busy = true;
    this.actionError = null;
    try {
      const token = this.resolveToken();
      const text = kind === 'markdown'
        ? await downloadMarkdown(this.retrospectiveId, token)
        : await downloadCsv(this.retrospectiveId, token);
      const blob = new Blob([text], {
        type: kind === 'markdown' ? 'text/markdown;charset=utf-8' : 'text/csv;charset=utf-8',
      });
      const url = URL.createObjectURL(blob);
      const anchor = document.createElement('a');
      anchor.href = url;
      anchor.download = kind === 'markdown' ? 'retrospective-summary.md' : 'retrospective-feedback.csv';
      document.body.appendChild(anchor);
      anchor.click();
      anchor.remove();
      URL.revokeObjectURL(url);
    } catch (error) {
      this.actionError = describeError(error, 'Could not export the summary.');
    } finally {
      this.busy = false;
    }
  }

  private renderFeedbackList(items: FeedbackSummaryItem[]) {
    if (items.length === 0) {
      return <p class="summary-empty">No feedback.</p>;
    }

    return (
      <ul class="summary-list">
        {items.map((item) => (
          <li class="summary-item" key={item.id}>
            <p class="summary-item__content">{item.content}</p>
            <p class="summary-item__meta">
              {item.authorDisplayName}
              {item.groupTitle ? ` · Group: ${item.groupTitle}` : ''} · Votes: {item.voteCount} · Reactions:{' '}
              {item.reactionCount}
            </p>
          </li>
        ))}
      </ul>
    );
  }

  private renderHighlights(items: FeedbackSummaryItem[], emptyText: string) {
    if (items.length === 0) {
      return <p class="summary-empty">{emptyText}</p>;
    }

    return (
      <ol class="summary-highlights">
        {items.map((item) => (
          <li key={item.id}>
            <span>{item.content}</span>
            <span class="summary-highlights__meta">
              {item.voteCount} votes · {item.reactionCount} reactions
            </span>
          </li>
        ))}
      </ol>
    );
  }

  private renderShareDialog() {
    if (!this.shareDialogOpen || !this.shareOptions) {
      return null;
    }

    const options = this.shareOptions;
    return (
      <div
        class="summary-modal-backdrop no-print"
        onClick={(event) => {
          if (event.target === event.currentTarget) {
            this.closeShareDialog();
          }
        }}
      >
        <div
          class="summary-modal"
          role="dialog"
          aria-modal="true"
          aria-labelledby="summary-share-title"
        >
          <header class="summary-modal__head">
            <div>
              <h2 id="summary-share-title">Share summary</h2>
              <p class="summary-modal__subtitle">Choose which teams can view this completed summary.</p>
            </div>
            <button
              class="summary-modal__close"
              type="button"
              aria-label="Close share dialog"
              onClick={() => this.closeShareDialog()}
            >
              ×
            </button>
          </header>

          {!options.allowsSummarySharing ? (
            <Fragment>
              <p class="summary-modal__note">
                <svg viewBox="0 0 24 24" aria-hidden="true">
                  <circle cx="12" cy="12" r="9" />
                  <path d="M12 11v5" />
                  <path d="M12 8h.01" />
                </svg>
                <span>Summary sharing is available on the Pro plan.</span>
              </p>
              <div class="summary-modal__actions">
                <button
                  class="btn"
                  type="button"
                  disabled={this.busy}
                  onClick={() => this.closeShareDialog()}
                >
                  Cancel
                </button>
                <button
                  class="btn btn--primary"
                  type="button"
                  onClick={() => navigate(`/plans/${options.workspaceId}`)}
                >
                  View plans
                </button>
              </div>
            </Fragment>
          ) : (
            <Fragment>
              {options.teams.length > 0 ? (
                <Fragment>
                  <div
                    class="summary-modal__options"
                    role="group"
                    aria-label={options.teams.length === 1 ? 'Share with team' : 'Share with teams'}
                  >
                    {options.teams.length > 1 ? (
                      <Fragment>
                        <label
                          class={{
                            'export-option': true,
                            'export-option--selected': this.allTeamsShared,
                          }}
                        >
                          <span class="export-option__icon" aria-hidden="true">
                            <svg viewBox="0 0 24 24">
                              <circle cx="9" cy="8" r="3" />
                              <path d="M3.5 19c.5-3 2.5-4.5 5.5-4.5s5 1.5 5.5 4.5" />
                              <path d="M16 5.5a3 3 0 0 1 0 5.8" />
                              <path d="M17.5 14.8c2 .5 3.3 1.9 3.7 4.2" />
                            </svg>
                          </span>
                          <span class="export-option__body">
                            <strong>All teams</strong>
                            <span class="export-option__description">Share with every team in this workspace</span>
                          </span>
                          <input
                            class="export-option__radio"
                            type="checkbox"
                            checked={this.allTeamsShared}
                            disabled={this.busy}
                            onChange={(event) =>
                              void this.toggleShareAllTeams((event.target as HTMLInputElement).checked)
                            }
                          />
                        </label>

                        <p class="summary-modal__section-label">Specific teams</p>
                      </Fragment>
                    ) : null}
                    {options.teams.map((team) => (
                      <label
                        class={{
                          'export-option': true,
                          'export-option--selected': team.isShared,
                        }}
                        key={team.id}
                      >
                        <span class="export-option__icon" aria-hidden="true">
                          <svg viewBox="0 0 24 24">
                            <path d="M4 7a2 2 0 0 1 2-2h4l2 2h6a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2z" />
                          </svg>
                        </span>
                        <span class="export-option__body">
                          <strong>{team.name}</strong>
                          <span class="export-option__description">Share with members of this team</span>
                        </span>
                        <input
                          class="export-option__radio"
                          type="checkbox"
                          checked={team.isShared}
                          disabled={this.busy}
                          onChange={(event) =>
                            void this.toggleShareTeam(team.id, (event.target as HTMLInputElement).checked)
                          }
                        />
                      </label>
                    ))}
                  </div>
                  <p class="summary-modal__note">
                    <svg viewBox="0 0 24 24" aria-hidden="true">
                      <circle cx="12" cy="12" r="9" />
                      <path d="M12 11v5" />
                      <path d="M12 8h.01" />
                    </svg>
                    <span>Summary will be shared with selected team members via email.</span>
                  </p>
                </Fragment>
              ) : (
                <p class="summary-modal__note">No teams exist in this workspace yet.</p>
              )}
              <div class="summary-modal__actions">
                <button
                  class="btn btn--primary"
                  type="button"
                  onClick={() => this.closeShareDialog()}
                >
                  Done
                </button>
              </div>
            </Fragment>
          )}
        </div>
      </div>
    );
  }

  private renderExportDialog() {
    if (!this.exportDialogOpen) {
      return null;
    }

    return (
      <div
        class="summary-modal-backdrop no-print"
        onClick={(event) => {
          if (event.target === event.currentTarget) {
            this.closeExportDialog();
          }
        }}
      >
        <div
          class="summary-modal"
          role="dialog"
          aria-modal="true"
          aria-labelledby="summary-export-title"
        >
          <header class="summary-modal__head">
            <div>
              <h2 id="summary-export-title">Export summary</h2>
              <p class="summary-modal__subtitle">Download or print this retrospective summary.</p>
            </div>
            <button
              class="summary-modal__close"
              type="button"
              aria-label="Close export dialog"
              disabled={this.busy}
              onClick={() => this.closeExportDialog()}
            >
              ×
            </button>
          </header>

          <div class="summary-modal__options" role="radiogroup" aria-label="Export format">
            <label
              class={{
                'export-option': true,
                'export-option--selected': this.exportFormat === 'markdown',
              }}
            >
              <span class="export-option__icon" aria-hidden="true">
                <svg viewBox="0 0 24 24">
                  <path d="M7 3h7l3 3v15H7z" />
                  <path d="M14 3v4h4" />
                  <path d="M9.5 12h5" />
                  <path d="M9.5 16h5" />
                </svg>
              </span>
              <span class="export-option__body">
                <strong>Markdown</strong>
                <span class="export-option__description">Export a Markdown summary document</span>
              </span>
              <input
                class="export-option__radio"
                type="radio"
                name="summary-export-format"
                value="markdown"
                checked={this.exportFormat === 'markdown'}
                onChange={() => { this.exportFormat = 'markdown'; }}
              />
            </label>

            <label
              class={{
                'export-option': true,
                'export-option--selected': this.exportFormat === 'csv',
              }}
            >
              <span class="export-option__icon" aria-hidden="true">
                <svg viewBox="0 0 24 24">
                  <rect x="4" y="4" width="16" height="16" rx="2" />
                  <path d="M4 10h16" />
                  <path d="M4 15h16" />
                  <path d="M10 4v16" />
                  <path d="M15 4v16" />
                </svg>
              </span>
              <span class="export-option__body">
                <strong>CSV</strong>
                <span class="export-option__description">Export a CSV feedback file</span>
              </span>
              <input
                class="export-option__radio"
                type="radio"
                name="summary-export-format"
                value="csv"
                checked={this.exportFormat === 'csv'}
                onChange={() => { this.exportFormat = 'csv'; }}
              />
            </label>

            <label
              class={{
                'export-option': true,
                'export-option--selected': this.exportFormat === 'print',
              }}
            >
              <span class="export-option__icon" aria-hidden="true">
                <svg viewBox="0 0 24 24">
                  <path d="M7 9V4h10v5" />
                  <rect x="4" y="9" width="16" height="7" rx="2" />
                  <path d="M7 14h10v6H7z" />
                </svg>
              </span>
              <span class="export-option__body">
                <strong>Print / Save PDF</strong>
                <span class="export-option__description">Open the print dialog to save as PDF</span>
              </span>
              <input
                class="export-option__radio"
                type="radio"
                name="summary-export-format"
                value="print"
                checked={this.exportFormat === 'print'}
                onChange={() => { this.exportFormat = 'print'; }}
              />
            </label>
          </div>

          <p class="summary-modal__note">
            <svg viewBox="0 0 24 24" aria-hidden="true">
              <circle cx="12" cy="12" r="9" />
              <path d="M12 11v5" />
              <path d="M12 8h.01" />
            </svg>
            <span>Markdown and CSV exports include the completed summary and action items.</span>
          </p>

          <div class="summary-modal__actions">
            <button
              class="btn"
              type="button"
              disabled={this.busy}
              onClick={() => this.closeExportDialog()}
            >
              Cancel
            </button>
            <button
              class="btn btn--primary"
              type="button"
              disabled={this.busy}
              onClick={() => void this.runExport()}
            >
              {this.busy ? 'Exporting…' : 'Export'}
            </button>
          </div>
        </div>
      </div>
    );
  }

  render() {
    if (this.loading) {
      return (
        <div class="page page--narrow">
          <p class="muted">
            <span class="spinner" aria-hidden="true"></span> Building the summary…
          </p>
        </div>
      );
    }

    if (this.error || !this.summary) {
      return (
        <div class="page page--narrow">
          <p class="error-banner" role="alert">
            {this.error ?? 'Summary not available.'}
          </p>
          <p>
            <button class="btn" type="button" onClick={() => navigate(`/retrospectives/${this.retrospectiveId}`)}>
              Back to the board
            </button>
          </p>
        </div>
      );
    }

    const summary = this.summary;

    return (
      <div class="page page--narrow summary-page">
        <div class="summary-toolbar no-print">
          {summary.canViewBoard ? (
            <button
              class="btn btn--ghost btn--small"
              type="button"
              onClick={() => navigate(`/retrospectives/${this.retrospectiveId}`)}
            >
              ← Back to board
            </button>
          ) : null}
          <div class="summary-toolbar__actions">
            {this.shareOptions?.canManageShares ? (
              <button
                class={{ 'icon-button': true, 'icon-button--active': this.shareDialogOpen }}
                type="button"
                aria-label="Share summary"
                title="Share summary"
                aria-haspopup="dialog"
                aria-expanded={this.shareDialogOpen}
                disabled={this.busy}
                onClick={() => this.openShareDialog()}
              >
                <svg viewBox="0 0 24 24" aria-hidden="true">
                  <circle cx="18" cy="5" r="3" />
                  <circle cx="6" cy="12" r="3" />
                  <circle cx="18" cy="19" r="3" />
                  <path d="M8.6 10.5l6.8-4" />
                  <path d="M8.6 13.5l6.8 4" />
                </svg>
              </button>
            ) : null}
            <button
              class={{ 'icon-button': true, 'icon-button--active': this.exportDialogOpen }}
              type="button"
              aria-label="Export summary"
              title="Export summary"
              aria-haspopup="dialog"
              aria-expanded={this.exportDialogOpen}
              disabled={this.busy}
              onClick={() => this.openExportDialog()}
            >
              <svg viewBox="0 0 24 24" aria-hidden="true">
                <path d="M14 4h6v6" />
                <path d="M11 13l9-9" />
                <path d="M19 14v4a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V7a2 2 0 0 1 2-2h4" />
              </svg>
            </button>
          </div>
        </div>

        {this.actionError ? (
          <p class="error-banner no-print" role="alert">
            {this.actionError}
          </p>
        ) : null}

        <article class="summary-sheet">
          <header class="summary-head">
            <p class="eyebrow">Retrospective summary</p>
            <h1>{summary.session.title}</h1>
            <dl class="summary-meta">
              <div>
                <dt>Team</dt>
                <dd>{summary.session.teamName}</dd>
              </div>
              <div>
                <dt>Date</dt>
                <dd>{formatDate(summary.session.date)}</dd>
              </div>
              <div>
                <dt>Participants</dt>
                <dd>{summary.session.participantCount}</dd>
              </div>
              <div>
                <dt>Template</dt>
                <dd>{templateLabel(summary.templateType)}</dd>
              </div>
            </dl>
          </header>

          {summary.categories.map((category) => (
            <section
              class={`summary-section summary-section--${columnAccent(category.title)}`}
              key={category.columnId}
            >
              <h2>{category.title}</h2>
              {this.renderFeedbackList(category.items)}
            </section>
          ))}

          <section class="summary-section">
            <h2>Discussion highlights</h2>
            <div class="summary-highlight-grid">
              <div>
                <h3>Most voted</h3>
                {this.renderHighlights(summary.discussionHighlights.mostVoted, 'No votes were cast.')}
              </div>
              <div>
                <h3>Most reacted</h3>
                {this.renderHighlights(summary.discussionHighlights.mostReacted, 'No reactions were added.')}
              </div>
            </div>

            <h3 class="summary-groups-title">Grouped topics</h3>
            {summary.discussionHighlights.groups.length === 0 ? (
              <p class="summary-empty">No groups were created.</p>
            ) : (
              <div class="summary-groups">
                {summary.discussionHighlights.groups.map((group) => (
                  <div class="summary-group" key={group.id}>
                    <h4>{group.title || 'Untitled stack'}</h4>
                    {group.items.length === 0 ? (
                      <p class="summary-empty">No feedback in this group.</p>
                    ) : (
                      <ul class="summary-list">
                        {group.items.map((item) => (
                          <li class="summary-item" key={item.id}>
                            <p class="summary-item__content">{item.content}</p>
                            <p class="summary-item__meta">
                              {item.authorDisplayName} · Votes: {item.voteCount} · Reactions: {item.reactionCount}
                            </p>
                          </li>
                        ))}
                      </ul>
                    )}
                  </div>
                ))}
              </div>
            )}
          </section>

          <section class="summary-section">
            <h2>Agreed action items</h2>
            {summary.actionItems.length === 0 ? (
              <p class="summary-empty">No action items were created.</p>
            ) : (
              <ul class="summary-actions">
                {summary.actionItems.map((action) => (
                  <li key={action.id}>
                    <p>{action.description}</p>
                    <p class="summary-item__meta">
                      Owner: {action.assignedToDisplayName ?? 'Unassigned'}
                      {action.dueDate ? ` · Due ${formatDate(action.dueDate)}` : ''} · {actionStatusLabel(action.status)}
                    </p>
                  </li>
                ))}
              </ul>
            )}
          </section>

          <section class="summary-section">
            <h2>Statistics</h2>
            <dl class="summary-stats">
              <div>
                <dt>Feedback items</dt>
                <dd>{summary.statistics.totalFeedbackItems}</dd>
              </div>
              <div>
                <dt>Votes</dt>
                <dd>{summary.statistics.totalVotes}</dd>
              </div>
              <div>
                <dt>Reactions</dt>
                <dd>{summary.statistics.totalReactions}</dd>
              </div>
              <div>
                <dt>Groups</dt>
                <dd>{summary.statistics.groupCount}</dd>
              </div>
              <div>
                <dt>Action items</dt>
                <dd>{summary.statistics.actionItemCount}</dd>
              </div>
              <div>
                <dt>Participants</dt>
                <dd>{summary.statistics.participantCount}</dd>
              </div>
            </dl>
          </section>
        </article>

        {this.renderShareDialog()}
        {this.renderExportDialog()}
      </div>
    );
  }
}
