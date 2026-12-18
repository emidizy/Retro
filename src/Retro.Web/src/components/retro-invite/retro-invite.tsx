import { Component, Fragment, Prop, State, h } from '@stencil/core';
import type { WorkspaceInvitationPreview } from '../../models/workspaces';
import { acceptWorkspaceInvitation, getWorkspaceInvitation } from '../../services/workspaces';
import { endSession, getSession } from '../../services/session';
import { navigate } from '../../services/router';
import { describeError, formatDate } from '../../utils/format';

@Component({
  tag: 'retro-invite',
  styleUrl: 'retro-invite.css',
  shadow: false,
})
export class RetroInvite {
  @Prop() token!: string;

  @State() private preview: WorkspaceInvitationPreview | null = null;

  @State() private loading = true;

  @State() private busy = false;

  @State() private error: string | null = null;

  async connectedCallback() {
    await this.load();
  }

  private get signedInEmail(): string {
    return getSession()?.user.email ?? '';
  }

  private get emailMatches(): boolean {
    return this.preview?.emailMatches === true;
  }

  private async load(): Promise<void> {
    this.loading = true;
    this.error = null;
    try {
      this.preview = await getWorkspaceInvitation(this.token);
    } catch (error) {
      this.error = describeError(error, 'Could not load the invitation.');
    } finally {
      this.loading = false;
    }
  }

  private async accept(): Promise<void> {
    this.busy = true;
    this.error = null;
    try {
      await acceptWorkspaceInvitation(this.token);
      navigate('/', true);
    } catch (error) {
      this.error = describeError(error, 'Could not accept the invitation.');
    } finally {
      this.busy = false;
    }
  }

  render() {
    if (this.loading) {
      return (
        <div class="page page--narrow">
          <p class="muted">
            <span class="spinner" aria-hidden="true"></span> Loading invitation…
          </p>
        </div>
      );
    }

    if (!this.preview) {
      return (
        <div class="page page--narrow invite-page">
          <div class="panel invite-card">
            <p class="eyebrow">Workspace invitation</p>
            <h1>Invitation unavailable</h1>
            {this.error ? (
              <p class="error-banner" role="alert">
                {this.error}
              </p>
            ) : null}
            <button class="btn" type="button" onClick={() => navigate('/', true)}>
              Go to workspaces
            </button>
          </div>
        </div>
      );
    }

    const preview = this.preview;

    return (
      <div class="page page--narrow invite-page">
        <div class="panel invite-card">
          <p class="eyebrow">Workspace invitation</p>
          <h1>Join {preview.workspaceName}</h1>
          <p class="muted">
            You have been invited to join <strong>{preview.workspaceName}</strong> as{' '}
            {preview.role === 'Admin' ? 'an admin' : 'a member'}.
          </p>

          <div class="invite-details">
            {this.emailMatches && preview.email ? (
              <div>
                <span class="muted">Invited email</span>
                <strong>{preview.email}</strong>
              </div>
            ) : (
              <div>
                <span class="muted">Signed in as</span>
                <strong>{this.signedInEmail}</strong>
              </div>
            )}
            <div>
              <span class="muted">Expires</span>
              <strong>{formatDate(preview.expiresAt)}</strong>
            </div>
          </div>

          {this.error ? (
            <p class="error-banner" role="alert">
              {this.error}
            </p>
          ) : null}

          {this.emailMatches ? (
            <button class="btn btn--primary" type="button" disabled={this.busy} onClick={() => void this.accept()}>
              {this.busy ? 'Joining…' : 'Accept invitation'}
            </button>
          ) : (
            <Fragment>
              <p class="notice">
                This invitation was sent to a different email address. Contact the person who sent the invite, or sign
                out and sign in with the invited email address.
              </p>
              <button class="btn" type="button" onClick={() => endSession()}>
                Sign out
              </button>
            </Fragment>
          )}
        </div>
      </div>
    );
  }
}
