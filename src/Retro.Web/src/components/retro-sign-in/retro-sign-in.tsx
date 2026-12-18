import { Component, State, h } from '@stencil/core';
import type { AuthConfig } from '../../models/identity';
import { devSignIn, getAuthConfig, signInWithGoogle } from '../../services/auth';
import { getReturnTo, navigate } from '../../services/router';
import { consumeSessionExpired } from '../../services/session';
import { describeError } from '../../utils/format';

declare global {
  interface Window {
    google?: any;
  }
}

@Component({
  tag: 'retro-sign-in',
  styleUrl: 'retro-sign-in.css',
  shadow: false,
})
export class RetroSignIn {
  @State() private config: AuthConfig | null = null;

  @State() private loadingConfig = true;

  @State() private busy = false;

  @State() private error: string | null = null;

  @State() private googleReady = false;

  @State() private accountClosed = false;

  @State() private sessionExpired = false;

  @State() private devEmail = '';

  @State() private devName = '';

  private googleButtonEl?: HTMLElement;

  private googleRendered = false;

  async connectedCallback() {
    this.accountClosed = sessionStorage.getItem('retro.accountClosed') === 'true';
    if (this.accountClosed) {
      sessionStorage.removeItem('retro.accountClosed');
    }

    this.sessionExpired = consumeSessionExpired();

    try {
      this.config = await getAuthConfig();
      if (this.config.googleClientId) {
        await this.initGoogle();
      }
    } catch (error) {
      this.error = describeError(error, 'Could not load sign-in options.');
    } finally {
      this.loadingConfig = false;
    }
  }

  componentDidRender() {
    this.renderGoogleButton();
  }

  private async initGoogle(): Promise<void> {
    try {
      await this.loadGoogleScript();
      window.google.accounts.id.initialize({
        client_id: this.config!.googleClientId,
        callback: (response: { credential?: string }) => void this.handleGoogleCredential(response),
      });
      this.googleReady = true;
    } catch (error) {
      this.error = describeError(error, 'Google sign-in could not be loaded.');
    }
  }

  private loadGoogleScript(): Promise<void> {
    return new Promise((resolve, reject) => {
      if (window.google?.accounts?.id) {
        resolve();
        return;
      }

      const existing = document.querySelector<HTMLScriptElement>('script[data-google-gis]');
      if (existing) {
        existing.addEventListener('load', () => resolve());
        existing.addEventListener('error', () => reject(new Error('Google sign-in could not be loaded.')));
        return;
      }

      const script = document.createElement('script');
      script.src = 'https://accounts.google.com/gsi/client';
      script.async = true;
      script.defer = true;
      script.dataset.googleGis = 'true';
      script.onload = () => resolve();
      script.onerror = () => reject(new Error('Google sign-in could not be loaded.'));
      document.head.appendChild(script);
    });
  }

  private renderGoogleButton(): void {
    if (!this.googleReady || this.googleRendered || !this.googleButtonEl || !window.google?.accounts?.id) {
      return;
    }

    window.google.accounts.id.renderButton(this.googleButtonEl, {
      theme: 'outline',
      size: 'large',
      width: 320,
      text: 'continue_with',
    });
    this.googleRendered = true;
  }

  private async handleGoogleCredential(response: { credential?: string }): Promise<void> {
    if (!response.credential) {
      this.error = 'Google did not return a credential.';
      return;
    }

    const returnTo = getReturnTo('/');
    this.busy = true;
    this.error = null;
    try {
      await signInWithGoogle(response.credential);
      navigate(returnTo, true);
    } catch (error) {
      this.error = describeError(error, 'Sign-in failed. Please try again.');
    } finally {
      this.busy = false;
    }
  }

  private async submitDev(event: Event): Promise<void> {
    event.preventDefault();
    const returnTo = getReturnTo('/');
    this.busy = true;
    this.error = null;
    try {
      await devSignIn(this.devEmail.trim(), this.devName.trim());
      navigate(returnTo, true);
    } catch (error) {
      this.error = describeError(error, 'Development sign-in failed.');
    } finally {
      this.busy = false;
    }
  }

  render() {
    return (
      <div class="signin">
        <section class="signin__hero">
          <p class="eyebrow">Team retrospectives</p>
          <h1 class="signin__title">Think it through, together.</h1>
          <p class="signin__lede">
            A shared board for what went well, what didn't, and what to try next — live, with the whole team.
          </p>

          <div class="signin__board" aria-hidden="true">
            <div class="preview-column preview-column--went">
              <span class="preview-column__label">Went well</span>
              <span class="preview-note preview-note--a"></span>
              <span class="preview-note preview-note--b"></span>
              <span class="preview-note preview-note--c"></span>
            </div>
            <div class="preview-column preview-column--miss">
              <span class="preview-column__label">Didn't go well</span>
              <span class="preview-note preview-note--a"></span>
              <span class="preview-note preview-note--b"></span>
            </div>
            <div class="preview-column preview-column--try">
              <span class="preview-column__label">Try next</span>
              <span class="preview-note preview-note--a"></span>
              <span class="preview-note preview-note--b"></span>
              <span class="preview-note preview-note--c"></span>
            </div>
          </div>

          <ul class="signin__points">
            <li>Join from a link, with or without an account.</li>
            <li>Anonymous notes, reactions and dot voting.</li>
            <li>Action items and a summary you can share.</li>
          </ul>
        </section>

        <section class="signin__access">
          <div class="panel signin__card">
            <h2>Sign in</h2>
            <p class="muted signin__card-lede">
              Use your Google account. Your personal workspace is created automatically.
            </p>

            {this.accountClosed ? (
              <div class="notice signin__closed" role="status">
                <strong>Your account is closed.</strong> You have been signed out and can no longer sign in. Your
                workspaces and retrospective data are retained for {this.config?.accountRetentionDays ?? 90} days and will be
                automatically deleted afterwards.{' '}
                {this.config?.supportEmail ? (
                  <span>
                    To request immediate deletion, email{' '}
                    <a href={`mailto:${this.config.supportEmail}`}>{this.config.supportEmail}</a>.
                  </span>
                ) : (
                  <span>To request immediate deletion, contact support.</span>
                )}
              </div>
            ) : null}

            {this.sessionExpired ? (
              <p class="notice" role="status">
                Your session has expired. Sign in again to continue.
              </p>
            ) : null}

            {this.error ? (
              <p class="error-banner" role="alert">
                {this.error}
              </p>
            ) : null}

            {this.loadingConfig ? (
              <p class="muted">
                <span class="spinner" aria-hidden="true"></span> Loading sign-in options…
              </p>
            ) : null}

            {!this.loadingConfig && this.config?.googleClientId ? (
              <div class="signin__google" ref={(el) => (this.googleButtonEl = el)}></div>
            ) : null}

            {!this.loadingConfig && this.config && !this.config.googleClientId ? (
              <p class="notice">
                Google sign-in is not configured on this server. Set <code>Authentication:Google:ClientId</code> to enable
                it.
              </p>
            ) : null}

            {!this.loadingConfig && this.config?.devLoginEnabled ? (
              <div class="signin__dev">
                <div class="signin__divider">
                  <span>Development sign-in</span>
                </div>
                <form onSubmit={(event) => this.submitDev(event)}>
                  <div class="field">
                    <label class="field__label" htmlFor="dev-email">
                      Email
                    </label>
                    <input
                      class="input"
                      id="dev-email"
                      type="email"
                      required
                      disabled={this.busy}
                      placeholder="you@example.com"
                      value={this.devEmail}
                      onInput={(event) => (this.devEmail = (event.target as HTMLInputElement).value)}
                    />
                  </div>
                  <div class="field">
                    <label class="field__label" htmlFor="dev-name">
                      Display name
                    </label>
                    <input
                      class="input"
                      id="dev-name"
                      type="text"
                      required
                      disabled={this.busy}
                      placeholder="Your name"
                      value={this.devName}
                      onInput={(event) => (this.devName = (event.target as HTMLInputElement).value)}
                    />
                  </div>
                  <button class="btn btn--primary signin__submit" type="submit" disabled={this.busy}>
                    {this.busy ? 'Signing in…' : 'Continue'}
                  </button>
                </form>
              </div>
            ) : null}
          </div>
        </section>
      </div>
    );
  }
}
