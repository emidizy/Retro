import { Component, Prop, State, h } from '@stencil/core';
import type { FeedbackSummaryItem, RetrospectiveSummary } from '../../models/summaries';
import { downloadCsv, downloadMarkdown, getSummary } from '../../services/summaries';
import { getRetroSession, getToken } from '../../services/session';
import { navigate } from '../../services/router';
import { actionStatusLabel, describeError, formatDate } from '../../utils/format';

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

  async connectedCallback() {
    this.loading = true;
    this.error = null;
    try {
      this.summary = await getSummary(this.retrospectiveId, this.resolveToken());
    } catch (error) {
      this.error = describeError(error, 'Could not load the summary.');
    } finally {
      this.loading = false;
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
          <button class="btn btn--ghost btn--small" type="button" onClick={() => navigate(`/retrospectives/${this.retrospectiveId}`)}>
            ← Back to board
          </button>
          <div class="summary-toolbar__actions">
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
            </dl>
          </header>

          <section class="summary-section summary-section--went-well">
            <h2>What went well</h2>
            {this.renderFeedbackList(summary.whatWentWell)}
          </section>

          <section class="summary-section summary-section--did-not">
            <h2>Challenges</h2>
            {this.renderFeedbackList(summary.challenges)}
          </section>

          <section class="summary-section summary-section--improve">
            <h2>Improvement opportunities</h2>
            {this.renderFeedbackList(summary.improvementOpportunities)}
          </section>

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
                    <h4>{group.title}</h4>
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
