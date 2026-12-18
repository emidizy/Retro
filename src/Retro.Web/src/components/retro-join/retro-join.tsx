import { Component, Prop, State, h } from '@stencil/core';
import { joinByInvitation } from '../../services/retrospectives';
import { getSession, setRetroSession } from '../../services/session';
import { navigate } from '../../services/router';
import { describeError } from '../../utils/format';

@Component({
  tag: 'retro-join',
  styleUrl: 'retro-join.css',
  shadow: false,
})
export class RetroJoin {
  @Prop() token!: string;

  @State() private displayName = '';

  @State() private isAnonymous = false;

  @State() private busy = false;

  @State() private error: string | null = null;

  connectedCallback() {
    const session = getSession();
    if (session) {
      this.displayName = session.user.displayName;
    }
  }

  private async submit(event: Event): Promise<void> {
    event.preventDefault();
    this.busy = true;
    this.error = null;
    try {
      const response = await joinByInvitation(this.token, {
        displayName: this.displayName.trim() || undefined,
        isAnonymous: this.isAnonymous,
      });
      setRetroSession(response.retrospectiveId, {
        token: response.token,
        participantId: response.participantId,
        retrospectiveId: response.retrospectiveId,
        displayName: response.displayName,
        isAnonymous: response.isAnonymous,
        isFacilitator: response.isFacilitator,
        signedIn: false,
      });
      navigate(`/retrospectives/${response.retrospectiveId}`);
    } catch (error) {
      this.error = describeError(error, 'Could not join the retrospective.');
    } finally {
      this.busy = false;
    }
  }

  render() {
    const session = getSession();

    return (
      <div class="join-page">
        <div class="panel join-card">
          <p class="eyebrow">Invitation</p>
          <h1>Join the retrospective</h1>
          <p class="muted">
            {session
              ? `You are signed in as ${session.user.email}. You can join with your name or anonymously.`
              : 'You can join with a display name, or anonymously. No account is needed.'}
          </p>

          {this.error ? (
            <p class="error-banner" role="alert">
              {this.error}
            </p>
          ) : null}

          <form class="join-form" onSubmit={(event) => this.submit(event)}>
            <div class="field">
              <label class="field__label" htmlFor="join-name">
                Display name
              </label>
              <input
                class="input"
                id="join-name"
                type="text"
                maxLength={200}
                disabled={this.busy || this.isAnonymous}
                placeholder={this.isAnonymous ? 'Anonymous' : 'How others will see you'}
                value={this.displayName}
                onInput={(event) => (this.displayName = (event.target as HTMLInputElement).value)}
              />
            </div>

            <label class="join-checkbox">
              <input
                type="checkbox"
                disabled={this.busy}
                checked={this.isAnonymous}
                onChange={(event) => (this.isAnonymous = (event.target as HTMLInputElement).checked)}
              />
              <span>Join anonymously</span>
            </label>

            <button class="btn btn--primary" type="submit" disabled={this.busy}>
              {this.busy ? 'Joining…' : 'Join retrospective'}
            </button>
          </form>
        </div>
      </div>
    );
  }
}
