import { Component, State, h } from '@stencil/core';
import { closeAccount as closeAccountRequest, getAuthConfig } from '../../services/auth';
import { confirmAction } from '../../services/confirm';
import { navigate } from '../../services/router';
import { endSession, getSession } from '../../services/session';
import { describeError, initials } from '../../utils/format';

@Component({
  tag: 'retro-account',
  styleUrl: 'retro-account.css',
  shadow: false,
})
export class RetroAccount {
  @State() private supportEmail: string | null = null;

  @State() private retentionDays = 90;

  @State() private busy = false;

  @State() private error: string | null = null;

  async connectedCallback() {
    try {
      const config = await getAuthConfig();
      this.supportEmail = config.supportEmail ?? null;
      this.retentionDays = config.accountRetentionDays ?? 90;
    } catch (error) {
      this.error = describeError(error, 'Could not load account settings.');
    }
  }

  private async closeAccount(): Promise<void> {
    if (this.busy) {
      return;
    }

    const confirmed = await confirmAction({
      title: 'Close your account?',
      message: `Closing your account signs you out immediately and prevents future sign-ins. Your workspaces and retrospective data are retained for ${this.retentionDays} days and will be automatically deleted afterwards.`,
      confirmLabel: 'Close account',
      cancelLabel: 'Keep account',
      danger: true,
    });
    if (!confirmed) {
      return;
    }

    this.busy = true;
    this.error = null;
    try {
      await closeAccountRequest();
      sessionStorage.setItem('retro.accountClosed', 'true');
      endSession();
      navigate('/signin', true);
    } catch (error) {
      this.error = describeError(error, 'Could not close your account.');
    } finally {
      this.busy = false;
    }
  }

  render() {
    const session = getSession();
    if (!session) {
      return null;
    }

    return (
      <div class="page page--narrow account-page">
        <p class="no-print">
          <button class="btn btn--ghost btn--small" type="button" onClick={() => navigate('/')}>
            ← Workspaces
          </button>
        </p>

        {this.error ? (
          <p class="error-banner" role="alert">
            {this.error}
          </p>
        ) : null}

        <header class="panel account-card account-profile">
          <div class="account-profile__avatar" aria-hidden="true">
            {initials(session.user.displayName)}
          </div>
          <div>
            <p class="eyebrow">Account</p>
            <h1>{session.user.displayName}</h1>
            <p class="muted">{session.user.email}</p>
          </div>
        </header>

        <section class="panel account-card account-danger">
          <div class="panel__header">
            <h2>Close account</h2>
          </div>
          <div class="panel__body account-danger__body">
            <p>Closing your account signs you out immediately and prevents future sign-ins.</p>
            <p class="muted">
              Your workspaces and retrospective data are retained for {this.retentionDays} days after closure and will be
              automatically deleted afterwards.{' '}
              {this.supportEmail ? (
                <span>
                  To request immediate deletion, email{' '}
                  <a href={`mailto:${this.supportEmail}`}>{this.supportEmail}</a>.
                </span>
              ) : (
                <span>To request immediate deletion, contact support.</span>
              )}
            </p>
            <div class="account-danger__actions">
              <button class="btn btn--danger" type="button" disabled={this.busy} onClick={() => void this.closeAccount()}>
                {this.busy ? 'Closing account…' : 'Close account'}
              </button>
            </div>
          </div>
        </section>
      </div>
    );
  }
}
