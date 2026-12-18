import { Component, State, h } from '@stencil/core';
import { StoredSession, endSession, getSession, onSessionChange } from '../../services/session';
import { currentPath, navigate, onRouteChange } from '../../services/router';
import { initials } from '../../utils/format';

const SignInPath = '/signin';
const HomePath = '/';

@Component({
  tag: 'retro-app',
  styleUrl: 'retro-app.css',
  shadow: false,
})
export class RetroApp {
  @State() private session: StoredSession | null = getSession();

  @State() private path: string = currentPath();

  private unsubscribeRoute?: () => void;

  private unsubscribeSession?: () => void;

  connectedCallback() {
    this.unsubscribeRoute = onRouteChange((path) => {
      this.path = path;
      this.guard();
    });

    this.unsubscribeSession = onSessionChange((session) => {
      this.session = session;
      this.guard();
    });

    this.guard();
  }

  disconnectedCallback() {
    this.unsubscribeRoute?.();
    this.unsubscribeSession?.();
  }

  private guard(): void {
    const isPublicPath =
      this.path === SignInPath ||
      this.path.startsWith('/join/') ||
      this.path.startsWith('/retrospectives/');

    if (this.session === null && !isPublicPath) {
      this.redirect(SignInPath);
      return;
    }

    if (this.session !== null && this.path === SignInPath) {
      this.redirect(HomePath);
    }
  }

  private redirect(path: string): void {
    this.path = path;
    navigate(path, true);
  }

  private renderRoute() {
    if (this.path === SignInPath) {
      return <retro-sign-in></retro-sign-in>;
    }

    const joinMatch = /^\/join\/([^/]+)$/.exec(this.path);
    if (joinMatch) {
      return <retro-join token={decodeURIComponent(joinMatch[1])}></retro-join>;
    }

    const summaryMatch = /^\/retrospectives\/([0-9a-fA-F-]{36})\/summary$/.exec(this.path);
    if (summaryMatch) {
      return <retro-summary retrospectiveId={summaryMatch[1]}></retro-summary>;
    }

    const retrospectiveMatch = /^\/retrospectives\/([0-9a-fA-F-]{36})$/.exec(this.path);
    if (retrospectiveMatch) {
      return <retro-board retrospectiveId={retrospectiveMatch[1]}></retro-board>;
    }

    if (this.session === null) {
      return null;
    }

    if (this.path === '/account') {
      return <retro-account></retro-account>;
    }

    const membersMatch = /^\/workspaces\/([0-9a-fA-F-]{36})\/members$/.exec(this.path);
    if (membersMatch) {
      return <retro-members workspaceId={membersMatch[1]}></retro-members>;
    }

    const teamMatch = /^\/teams\/([0-9a-fA-F-]{36})$/.exec(this.path);
    if (teamMatch) {
      return <retro-team teamId={teamMatch[1]}></retro-team>;
    }

    const plansMatch = /^\/plans\/([0-9a-fA-F-]{36})$/.exec(this.path);
    if (plansMatch) {
      return <retro-plans workspaceId={plansMatch[1]}></retro-plans>;
    }

    if (this.path === HomePath) {
      return <retro-dashboard></retro-dashboard>;
    }

    return (
      <div class="page page--narrow">
        <div class="panel">
          <div class="panel__body">
            <h2>Nothing here</h2>
            <p class="muted">The page you were looking for does not exist.</p>
            <p>
              <a
                href={HomePath}
                onClick={(event) => {
                  event.preventDefault();
                  navigate(HomePath);
                }}
              >
                Back to your workspaces
              </a>
            </p>
          </div>
        </div>
      </div>
    );
  }

  render() {
    return (
      <div class="app-shell">
        <header class="site-header">
          <div class="site-header__inner">
            <a
              class="brand"
              href={HomePath}
              onClick={(event) => {
                event.preventDefault();
                if (this.session) {
                  navigate(HomePath);
                }
              }}
            >
              <img src="/assets/retro-icon.svg" alt="" />
              Retro
            </a>

            {this.session ? (
              <div class="site-header__account">
                <button
                  class={{
                    'site-header__user': true,
                    'site-header__user--link': true,
                    'site-header__user--active': this.path === '/account',
                  }}
                  type="button"
                  aria-label="Account"
                  aria-current={this.path === '/account' ? 'page' : undefined}
                  title="Account"
                  onClick={() => navigate('/account')}
                >
                  <span class="avatar" aria-hidden="true">
                    {initials(this.session.user.displayName)}
                  </span>
                  {this.session.user.displayName}
                </button>
                <button class="btn btn--ghost btn--small" type="button" onClick={() => endSession()}>
                  Sign out
                </button>
              </div>
            ) : null}
          </div>
        </header>

        <main>{this.renderRoute()}</main>
      </div>
    );
  }
}
