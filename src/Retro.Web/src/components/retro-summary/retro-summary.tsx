import { Component, Prop, State, h } from '@stencil/core';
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

  @State() private sharePanelOpen = false;

  @State() private shareAllTeams = false;

  @State() private shareTeamIds: string[] = [];

  @State() private shareNotice: string | null = null;

  async connectedCallback() {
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

  private async loadShareOptions(): Promise<void> {
    try {
      this.shareOptions = await getSummaryShareOptions(this.retrospectiveId, this.resolveToken());
    } catch {
      this.shareOptions = null;
    }
  }

  private openSharePanel(): void {
    const options = this.shareOptions;
    if (!options) {
      return;
    }

    const sharedTeamIds = options.teams.filter((team) => team.isShared).map((team) => team.id);
    this.shareAllTeams = options.teams.length > 0 && sharedTeamIds.length === options.teams.length;
    this.shareTeamIds = this.shareAllTeams ? [] : sharedTeamIds;
    this.shareNotice = null;
    this.actionError = null;
    this.sharePanelOpen = true;
  }

  private toggleShareAllTeams(checked: boolean): void {
    this.shareAllTeams = checked;
    if (checked) {
      this.shareTeamIds = [];
    }
  }

  private toggleShareTeam(teamId: string, checked: boolean): void {
    this.shareTeamIds = checked
      ? [...this.shareTeamIds, teamId]
      : this.shareTeamIds.filter((id) => id !== teamId);
  }

  private async submitShare(): Promise<void> {
    if (!this.shareAllTeams && this.shareTeamIds.length === 0) {
      this.actionError = 'Select at least one team or all teams.';
      return;
    }

    this.busy = true;
    this.actionError = null;
    this.shareNotice = null;
    try {
      this.shareOptions = await shareSummary(
        this.retrospectiveId,
        {
          allTeams: this.shareAllTeams,
          teamIds: this.shareAllTeams ? [] : this.shareTeamIds,
        },
        this.resolveToken(),
      );
      this.sharePanelOpen = false;
      this.shareNotice = 'Summary sharing updated. Newly included teams were notified by email.';
    } catch (error) {
      this.actionError = describeError(error, 'Could not update summary sharing.');
    } finally {
      this.busy = false;
    }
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
              <button class="btn" type="button" disabled={this.busy} onClick={() => this.openSharePanel()}>
                Share summary
              </button>
            ) : null}
            <button class="btn" type="button" disabled={this.busy} onClick={() => void this.download('markdown')}>
              Download Markdown
            </button>
            <button class="btn" type="button" disabled={this.busy} onClick={() => void this.download('csv')}>
              Download CSV
            </button>
            <button class="btn btn--primary" type="button" onClick={() => window.print()}>
              Print / Save PDF
            </button>
          </div>
        </div>

        {this.actionError ? (
          <p class="error-banner no-print" role="alert">
            {this.actionError}
          </p>
        ) : null}

        {this.shareNotice ? (
          <p class="notice no-print" role="status">
            {this.shareNotice}
          </p>
        ) : null}

        {this.sharePanelOpen && this.shareOptions ? (
          <section class="panel summary-share-panel no-print">
            <div class="summary-share-panel__head">
              <div>
                <h2>Share summary</h2>
                <p class="muted">Choose which teams in this workspace can view the completed summary.</p>
              </div>
              <button
                class="btn btn--ghost btn--small"
                type="button"
                disabled={this.busy}
                onClick={() => {
                  this.sharePanelOpen = false;
                  this.actionError = null;
                }}
              >
                Close
              </button>
            </div>

            {!this.shareOptions.allowsSummarySharing ? (
              <div class="notice summary-share-lock">
                <p>Summary sharing is available on the Pro plan.</p>
                <button
                  class="btn btn--primary btn--small"
                  type="button"
                  onClick={() => navigate(`/plans/${this.shareOptions!.workspaceId}`)}
                >
                  View plans
                </button>
              </div>
            ) : (
              <form
                class="summary-share-form"
                onSubmit={(event) => {
                  event.preventDefault();
                  void this.submitShare();
                }}
              >
                <label class="checkbox-row">
                  <input
                    type="checkbox"
                    checked={this.shareAllTeams}
                    disabled={this.busy}
                    onChange={(event) => this.toggleShareAllTeams((event.target as HTMLInputElement).checked)}
                  />
                  <span>All teams</span>
                </label>
                {!this.shareAllTeams ? (
                  this.shareOptions.teams.length > 0 ? (
                    <div class="summary-share-teams">
                      {this.shareOptions.teams.map((team) => (
                        <label class="checkbox-row" key={team.id}>
                          <input
                            type="checkbox"
                            checked={this.shareTeamIds.includes(team.id)}
                            disabled={this.busy}
                            onChange={(event) =>
                              this.toggleShareTeam(team.id, (event.target as HTMLInputElement).checked)
                            }
                          />
                          <span>{team.name}</span>
                        </label>
                      ))}
                    </div>
                  ) : (
                    <p class="muted">No teams exist in this workspace yet.</p>
                  )
                ) : null}
                <p class="muted summary-share-hint">
                  Team members receive an email notification when a summary is newly shared with their team.
                </p>
                <div class="summary-share-actions">
                  <button class="btn btn--primary" type="submit" disabled={this.busy}>
                    {this.busy ? 'Saving…' : 'Save sharing'}
                  </button>
                </div>
              </form>
            )}
          </section>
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
      </div>
    );
  }
}
