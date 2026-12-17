import { Component, Fragment, Prop, State, h } from '@stencil/core';
import type { HubConnection } from '@microsoft/signalr';
import {
  ActionItem,
  ActionItemStatus,
  FeedbackCategory,
  FeedbackItem,
  FeedbackGroup,
  Participant,
  ReactionSummary,
  ReactionType,
  RetroSession,
  RetrospectiveDetail,
} from '../../models/types';
import { ApiError } from '../../services/api';
import {
  addReaction,
  addVote,
  completeRetrospective,
  createAction,
  createFeedback,
  createGroup,
  deleteAction,
  deleteFeedback,
  deleteGroup,
  discussRetrospective,
  generateInvitation,
  getRetrospective,
  joinRetrospective,
  lockRetrospective,
  moveFeedback,
  removeReaction,
  removeVote,
  revokeInvitation,
  startRetrospective,
  updateAction,
  updateFeedback,
  updateGroup,
} from '../../services/retro';
import { connectRetroRealtime } from '../../services/realtime';
import { getRetroSession, getSession, setRetroSession } from '../../services/session';
import { navigate } from '../../services/router';
import {
  actionStatusLabel,
  categoryMeta,
  categoryOrder,
  describeError,
  formatDate,
  formatDateTime,
  initials,
  reactionMeta,
  statusClass,
  statusLabel,
  templateLabel,
} from '../../utils/format';

@Component({
  tag: 'retro-board',
  styleUrl: 'retro-board.css',
  shadow: false,
})
export class RetroBoard {
  @Prop() retrospectiveId!: string;

  @State() private detail: RetrospectiveDetail | null = null;

  @State() private retroSession: RetroSession | null = null;

  @State() private loading = true;

  @State() private busy = false;

  @State() private error: string | null = null;

  @State() private actionError: string | null = null;

  @State() private realtimeStatus: 'connecting' | 'connected' | 'reconnecting' | 'disconnected' | 'offline' = 'connecting';

  @State() private newFeedbackCategory: FeedbackCategory = 'WentWell';

  @State() private newFeedbackContent = '';

  @State() private newFeedbackAnonymous = false;

  @State() private editingFeedbackId: string | null = null;

  @State() private editContent = '';

  @State() private editAnonymous = false;

  @State() private newGroupTitle = '';

  @State() private editingGroupId: string | null = null;

  @State() private editGroupTitle = '';

  @State() private invitationLink: string | null = null;

  @State() private copiedInvite = false;

  @State() private newActionDescription = '';

  @State() private newActionAssignee = '';

  @State() private newActionDueDate = '';

  @State() private newActionFeedbackId = '';

  @State() private editingActionId: string | null = null;

  @State() private editActionDescription = '';

  @State() private editActionAssignee = '';

  @State() private editActionDueDate = '';

  @State() private editActionStatus: ActionItemStatus = 'Open';

  private connection: HubConnection | null = null;

  private token: string | null = null;

  private ownFeedbackIds = new Set<string>();

  private destroyed = false;

  async connectedCallback() {
    await this.initialize();
  }

  disconnectedCallback() {
    this.destroyed = true;
    void this.connection?.stop();
    this.connection = null;
  }

  private async initialize(): Promise<void> {
    this.loading = true;
    this.error = null;
    try {
      let session = getRetroSession(this.retrospectiveId);
      let token = session?.token ?? null;

      if (!session) {
        const userSession = getSession();
        if (!userSession) {
          this.error = 'Open the invitation link again or sign in to join this retrospective.';
          return;
        }

        try {
          const joined = await joinRetrospective(this.retrospectiveId, {
            displayName: userSession.user.displayName,
            isAnonymous: false,
          });
          session = {
            token: joined.token,
            participantId: joined.participantId,
            retrospectiveId: joined.retrospectiveId,
            displayName: joined.displayName,
            isAnonymous: joined.isAnonymous,
            isFacilitator: joined.isFacilitator,
          };
          setRetroSession(this.retrospectiveId, session);
          token = joined.token;
        } catch (error) {
          if (error instanceof ApiError && (error.status === 409 || error.status === 403)) {
            token = userSession.token;
          } else {
            throw error;
          }
        }
      }

      if (!token) {
        throw new Error('No access token is available for this retrospective.');
      }

      this.token = token;
      this.retroSession = session;
      await this.reloadDetail();

      if (this.detail && this.detail.status !== 'Completed' && !this.destroyed) {
        await this.connectRealtime();
      } else if (this.detail) {
        this.realtimeStatus = 'offline';
      }
    } catch (error) {
      this.error = describeError(error, 'Unable to load the retrospective.');
    } finally {
      this.loading = false;
    }
  }

  private async reloadDetail(): Promise<void> {
    if (!this.token) {
      return;
    }

    const detail = await getRetrospective(this.retrospectiveId, this.token);
    this.detail = detail;
    this.ownFeedbackIds = new Set(detail.feedback.filter((item) => item.isOwn).map((item) => item.id));
  }

  private async connectRealtime(): Promise<void> {
    if (!this.token) {
      return;
    }

    this.realtimeStatus = 'connecting';
    try {
      this.connection = await connectRetroRealtime(this.retrospectiveId, this.token, {
        onEvent: (event, payload) => this.handleRealtimeEvent(event, payload),
        onReconnected: () => void this.reloadDetail(),
        onStatus: (status) => (this.realtimeStatus = status),
      });
    } catch {
      this.realtimeStatus = 'disconnected';
    }
  }

  private handleRealtimeEvent(event: string, payload: any): void {
    const detail = this.detail;
    if (this.destroyed || !detail) {
      return;
    }

    switch (event) {
      case 'ParticipantJoined': {
        const participant = payload as Participant;
        const exists = detail.participants.some((item) => item.id === participant.id);
        this.detail = {
          ...detail,
          participants: exists
            ? detail.participants.map((item) => (item.id === participant.id ? participant : item))
            : [...detail.participants, participant],
        };
        break;
      }
      case 'ParticipantLeft':
        this.detail = {
          ...detail,
          participants: detail.participants.filter((item) => item.id !== payload.id),
        };
        break;
      case 'FeedbackCreated':
        this.applyFeedbackUpsert(payload as FeedbackItem);
        break;
      case 'FeedbackUpdated':
      case 'FeedbackMoved':
        this.applyFeedbackUpsert(payload as FeedbackItem);
        break;
      case 'FeedbackDeleted':
        this.ownFeedbackIds.delete(payload.feedbackItemId);
        this.detail = {
          ...detail,
          feedback: detail.feedback.filter((item) => item.id !== payload.feedbackItemId),
        };
        break;
      case 'FeedbackGroupCreated':
        if (!detail.groups.some((group) => group.id === payload.id)) {
          this.detail = { ...detail, groups: [...detail.groups, payload as FeedbackGroup] };
        }
        break;
      case 'FeedbackGroupUpdated':
        this.detail = {
          ...detail,
          groups: detail.groups.map((group) => (group.id === payload.id ? (payload as FeedbackGroup) : group)),
        };
        break;
      case 'FeedbackGroupDeleted':
        this.detail = {
          ...detail,
          groups: detail.groups.filter((group) => group.id !== payload.feedbackGroupId),
          feedback: detail.feedback.map((item) =>
            item.groupId === payload.feedbackGroupId ? { ...item, groupId: null } : item,
          ),
        };
        break;
      case 'ReactionAdded':
      case 'ReactionRemoved':
        this.applyReactionEvent(payload, event === 'ReactionAdded');
        break;
      case 'VoteAdded':
      case 'VoteRemoved':
        this.applyVoteEvent(payload, event === 'VoteAdded');
        break;
      case 'ActionItemCreated':
      case 'ActionItemUpdated':
        this.upsertAction(payload as ActionItem);
        break;
      case 'ActionItemDeleted':
        this.detail = {
          ...detail,
          actionItems: detail.actionItems.filter((action) => action.id !== payload.actionItemId),
        };
        break;
      case 'RetrospectiveStatusChanged':
        this.detail = {
          ...detail,
          status: payload.status,
          isFeedbackLocked: payload.isFeedbackLocked,
          startsAt: payload.startsAt ?? detail.startsAt,
          completedAt: payload.completedAt ?? detail.completedAt,
        };
        break;
    }
  }

  private applyFeedbackUpsert(incoming: FeedbackItem): void {
    const detail = this.detail;
    if (!detail) {
      return;
    }

    const existing = detail.feedback.find((item) => item.id === incoming.id);
    const isOwn = incoming.isOwn || this.ownFeedbackIds.has(incoming.id);
    const merged = existing ? mergeFeedbackUpdate(existing, incoming, isOwn) : { ...incoming, isOwn };

    this.detail = {
      ...detail,
      feedback: existing
        ? detail.feedback.map((item) => (item.id === incoming.id ? merged : item))
        : [...detail.feedback, merged],
    };
  }

  private applyReactionEvent(payload: any, added: boolean): void {
    const detail = this.detail;
    if (!detail || !payload) {
      return;
    }

    const currentParticipantId = detail.currentParticipantId ?? this.retroSession?.participantId ?? null;
    const isSelf = payload.participantId === currentParticipantId;
    this.detail = {
      ...detail,
      feedback: detail.feedback.map((item) => {
        if (item.id !== payload.feedbackItemId) {
          return item;
        }

        const existing = item.reactionCounts.find((summary) => summary.reactionType === payload.reactionType);
        const reactedByMe = isSelf ? added : existing?.reactedByMe ?? false;
        const next: ReactionSummary = {
          reactionType: payload.reactionType,
          count: payload.count,
          reactedByMe,
        };
        const others = item.reactionCounts.filter((summary) => summary.reactionType !== payload.reactionType);
        return { ...item, reactionCounts: [...others, next] };
      }),
    };
  }

  private applyVoteEvent(payload: any, added: boolean): void {
    const detail = this.detail;
    if (!detail || !payload) {
      return;
    }

    const currentParticipantId = detail.currentParticipantId ?? this.retroSession?.participantId ?? null;
    const isSelf = payload.participantId === currentParticipantId;
    this.detail = {
      ...detail,
      feedback: detail.feedback.map((item) =>
        item.id === payload.feedbackItemId
          ? { ...item, voteCount: payload.voteCount, hasVoted: isSelf ? added : item.hasVoted }
          : item,
      ),
    };
  }

  private upsertAction(action: ActionItem): void {
    const detail = this.detail;
    if (!detail) {
      return;
    }

    const exists = detail.actionItems.some((item) => item.id === action.id);
    this.detail = {
      ...detail,
      actionItems: exists
        ? detail.actionItems.map((item) => (item.id === action.id ? action : item))
        : [...detail.actionItems, action],
    };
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

  private async submitFeedback(event: Event): Promise<void> {
    event.preventDefault();
    const content = this.newFeedbackContent.trim();
    if (!content || !this.token) {
      return;
    }

    await this.run(async () => {
      const created = await createFeedback(
        this.retrospectiveId,
        content,
        this.newFeedbackCategory,
        this.newFeedbackAnonymous,
        this.token!,
      );
      this.ownFeedbackIds.add(created.id);
      this.applyFeedbackUpsert(created);
      this.newFeedbackContent = '';
      this.newFeedbackAnonymous = false;
    }, 'Could not post the feedback.');
  }

  private startEditFeedback(item: FeedbackItem): void {
    this.editingFeedbackId = item.id;
    this.editContent = item.content;
    this.editAnonymous = item.isAnonymous;
    this.actionError = null;
  }

  private cancelEditFeedback(): void {
    this.editingFeedbackId = null;
    this.editContent = '';
    this.editAnonymous = false;
  }

  private async saveFeedback(item: FeedbackItem): Promise<void> {
    const content = this.editContent.trim();
    if (!content || !this.token) {
      return;
    }

    await this.run(async () => {
      const updated = await updateFeedback(item.id, content, this.editAnonymous, this.token!);
      this.ownFeedbackIds.add(updated.id);
      this.applyFeedbackUpsert(updated);
      this.cancelEditFeedback();
    }, 'Could not update the feedback.');
  }

  private async removeFeedback(item: FeedbackItem): Promise<void> {
    if (!this.token || !window.confirm('Delete this feedback item?')) {
      return;
    }

    await this.run(async () => {
      await deleteFeedback(item.id, this.token!);
      this.ownFeedbackIds.delete(item.id);
      if (this.detail) {
        this.detail = {
          ...this.detail,
          feedback: this.detail.feedback.filter((feedback) => feedback.id !== item.id),
        };
      }
    }, 'Could not delete the feedback.');
  }

  private async changeCategory(item: FeedbackItem, category: FeedbackCategory): Promise<void> {
    if (!this.token || category === item.category) {
      return;
    }

    await this.run(async () => {
      const updated = await moveFeedback(item.id, { category }, this.token!);
      this.applyFeedbackUpsert(updated);
    }, 'Could not move the feedback.');
  }

  private async changeGroup(item: FeedbackItem, groupId: string): Promise<void> {
    if (!this.token) {
      return;
    }

    await this.run(async () => {
      const updated = groupId
        ? await moveFeedback(item.id, { groupId }, this.token!)
        : await moveFeedback(item.id, { removeFromGroup: true }, this.token!);
      this.applyFeedbackUpsert(updated);
    }, 'Could not change the feedback group.');
  }

  private async toggleReaction(item: FeedbackItem, reactionType: ReactionType): Promise<void> {
    if (!this.token) {
      return;
    }

    await this.run(async () => {
      const existing = item.reactionCounts.find((summary) => summary.reactionType === reactionType);
      const summary = existing?.reactedByMe
        ? await removeReaction(item.id, reactionType, this.token!)
        : await addReaction(item.id, reactionType, this.token!);
      this.detail = this.detail
        ? {
            ...this.detail,
            feedback: this.detail.feedback.map((feedback) =>
              feedback.id === item.id
                ? {
                    ...feedback,
                    reactionCounts: [
                      ...feedback.reactionCounts.filter((entry) => entry.reactionType !== reactionType),
                      summary,
                    ],
                  }
                : feedback,
            ),
          }
        : null;
    }, 'Could not update the reaction.');
  }

  private async toggleVote(item: FeedbackItem): Promise<void> {
    if (!this.token) {
      return;
    }

    await this.run(async () => {
      const voteCount = item.hasVoted ? await removeVote(item.id, this.token!) : await addVote(item.id, this.token!);
      if (this.detail) {
        this.detail = {
          ...this.detail,
          feedback: this.detail.feedback.map((feedback) =>
            feedback.id === item.id
              ? { ...feedback, voteCount, hasVoted: !item.hasVoted }
              : feedback,
          ),
        };
      }
    }, 'Could not update the vote.');
  }

  private async submitGroup(event: Event): Promise<void> {
    event.preventDefault();
    const title = this.newGroupTitle.trim();
    if (!title || !this.token) {
      return;
    }

    await this.run(async () => {
      const created = await createGroup(this.retrospectiveId, title, this.token!);
      if (this.detail && !this.detail.groups.some((group) => group.id === created.id)) {
        this.detail = { ...this.detail, groups: [...this.detail.groups, created] };
      }
      this.newGroupTitle = '';
    }, 'Could not create the group.');
  }

  private startEditGroup(group: FeedbackGroup): void {
    this.editingGroupId = group.id;
    this.editGroupTitle = group.title;
  }

  private async saveGroup(group: FeedbackGroup): Promise<void> {
    const title = this.editGroupTitle.trim();
    if (!title || !this.token) {
      return;
    }

    await this.run(async () => {
      const updated = await updateGroup(group.id, title, this.token!);
      if (this.detail) {
        this.detail = {
          ...this.detail,
          groups: this.detail.groups.map((entry) => (entry.id === updated.id ? updated : entry)),
        };
      }
      this.editingGroupId = null;
      this.editGroupTitle = '';
    }, 'Could not rename the group.');
  }

  private async removeGroup(group: FeedbackGroup): Promise<void> {
    if (!this.token || !window.confirm(`Delete the group "${group.title}"? Its feedback will stay on the board.`)) {
      return;
    }

    await this.run(async () => {
      await deleteGroup(group.id, this.token!);
      if (this.detail) {
        this.detail = {
          ...this.detail,
          groups: this.detail.groups.filter((entry) => entry.id !== group.id),
          feedback: this.detail.feedback.map((item) =>
            item.groupId === group.id ? { ...item, groupId: null } : item,
          ),
        };
      }
    }, 'Could not delete the group.');
  }

  private async submitAction(event: Event): Promise<void> {
    event.preventDefault();
    const description = this.newActionDescription.trim();
    if (!description || !this.token) {
      return;
    }

    await this.run(async () => {
      const created = await createAction(
        this.retrospectiveId,
        {
          description,
          feedbackItemId: this.newActionFeedbackId || null,
          assignedToParticipantId: this.newActionAssignee || null,
          dueDate: this.newActionDueDate || null,
        },
        this.token!,
      );
      this.upsertAction(created);
      this.newActionDescription = '';
      this.newActionAssignee = '';
      this.newActionDueDate = '';
      this.newActionFeedbackId = '';
    }, 'Could not create the action item.');
  }

  private startEditAction(action: ActionItem): void {
    this.editingActionId = action.id;
    this.editActionDescription = action.description;
    this.editActionAssignee = action.assignedToParticipantId ?? '';
    this.editActionDueDate = action.dueDate ?? '';
    this.editActionStatus = action.status;
  }

  private cancelEditAction(): void {
    this.editingActionId = null;
  }

  private async saveAction(action: ActionItem): Promise<void> {
    const description = this.editActionDescription.trim();
    if (!description || !this.token) {
      return;
    }

    await this.run(async () => {
      const updated = await updateAction(
        action.id,
        {
          description,
          assignedToParticipantId: this.editActionAssignee || null,
          dueDate: this.editActionDueDate || null,
          status: this.editActionStatus,
        },
        this.token!,
      );
      this.upsertAction(updated);
      this.cancelEditAction();
    }, 'Could not update the action item.');
  }

  private async removeActionItem(action: ActionItem): Promise<void> {
    if (!this.token || !window.confirm('Delete this action item?')) {
      return;
    }

    await this.run(async () => {
      await deleteAction(action.id, this.token!);
      if (this.detail) {
        this.detail = {
          ...this.detail,
          actionItems: this.detail.actionItems.filter((entry) => entry.id !== action.id),
        };
      }
    }, 'Could not delete the action item.');
  }

  private async transition(kind: 'start' | 'discuss' | 'complete'): Promise<void> {
    if (!this.token) {
      return;
    }

    if (kind === 'complete' && !window.confirm('Complete the retrospective? The board becomes read-only.')) {
      return;
    }

    await this.run(async () => {
      if (kind === 'start') {
        await startRetrospective(this.retrospectiveId, this.token!);
      } else if (kind === 'discuss') {
        await discussRetrospective(this.retrospectiveId, this.token!);
      } else {
        await completeRetrospective(this.retrospectiveId, this.token!);
      }
      await this.reloadDetail();
    }, 'Could not change the session stage.');
  }

  private async toggleLock(): Promise<void> {
    const detail = this.detail;
    if (!detail || !this.token) {
      return;
    }

    await this.run(async () => {
      await lockRetrospective(this.retrospectiveId, !detail.isFeedbackLocked, this.token!);
      await this.reloadDetail();
    }, 'Could not change the submission lock.');
  }

  private async generateInvite(): Promise<void> {
    if (!this.token) {
      return;
    }

    await this.run(async () => {
      const invitation = await generateInvitation(this.retrospectiveId, this.token!);
      this.invitationLink = `${window.location.origin}/join/${invitation.token}`;
      this.copiedInvite = false;
      if (this.detail) {
        this.detail = {
          ...this.detail,
          invitationIsActive: true,
          invitationExpiresAt: invitation.expiresAt,
        };
      }
    }, 'Could not create an invitation link.');
  }

  private async copyInvite(): Promise<void> {
    if (!this.invitationLink) {
      return;
    }

    try {
      await navigator.clipboard.writeText(this.invitationLink);
      this.copiedInvite = true;
    } catch {
      this.actionError = 'Could not copy automatically. Select the link and copy it manually.';
    }
  }

  private async revokeInvite(): Promise<void> {
    if (!this.token || !window.confirm('Revoke the current invitation link?')) {
      return;
    }

    await this.run(async () => {
      await revokeInvitation(this.retrospectiveId, this.token!);
      this.invitationLink = null;
      this.copiedInvite = false;
      if (this.detail) {
        this.detail = { ...this.detail, invitationIsActive: false, invitationExpiresAt: null };
      }
    }, 'Could not revoke the invitation.');
  }

  private feedbackFor(category: FeedbackCategory): FeedbackItem[] {
    const items = (this.detail?.feedback ?? []).filter((item) => item.category === category);
    if (this.detail?.status === 'Discussing') {
      return [...items].sort((a, b) => b.voteCount - a.voteCount || a.createdAt.localeCompare(b.createdAt));
    }

    return [...items].sort((a, b) => a.createdAt.localeCompare(b.createdAt));
  }

  private groupTitle(groupId?: string | null): string | null {
    if (!groupId) {
      return null;
    }

    return this.detail?.groups.find((group) => group.id === groupId)?.title ?? null;
  }

  private groupCount(groupId: string): number {
    return (this.detail?.feedback ?? []).filter((item) => item.groupId === groupId).length;
  }

  private renderRealtimeStatus() {
    const labels: Record<string, string> = {
      connecting: 'Connecting',
      connected: 'Live',
      reconnecting: 'Reconnecting',
      disconnected: 'Offline',
      offline: 'Read-only',
    };

    return (
      <span class={`live-state live-state--${this.realtimeStatus}`}>
        <span class="live-state__dot" aria-hidden="true"></span>
        {labels[this.realtimeStatus]}
      </span>
    );
  }

  private renderControls(detail: RetrospectiveDetail, isFacilitator: boolean) {
    if (!isFacilitator) {
      return null;
    }

    const isCompleted = detail.status === 'Completed';

    return (
      <div class="board-controls">
        <div class="board-controls__stages">
          {detail.status === 'Draft' ? (
            <button class="btn btn--primary" type="button" disabled={this.busy} onClick={() => void this.transition('start')}>
              Start session
            </button>
          ) : null}

          {detail.status === 'Collecting' ? (
            <>
              <button class="btn btn--primary" type="button" disabled={this.busy} onClick={() => void this.transition('discuss')}>
                Move to discussion
              </button>
              <button class="btn" type="button" disabled={this.busy} onClick={() => void this.toggleLock()}>
                {detail.isFeedbackLocked ? 'Unlock submissions' : 'Lock submissions'}
              </button>
            </>
          ) : null}

          {detail.status === 'Discussing' ? (
            <>
              <button class="btn btn--primary" type="button" disabled={this.busy} onClick={() => void this.transition('complete')}>
                Complete session
              </button>
              <button class="btn" type="button" disabled={this.busy} onClick={() => void this.toggleLock()}>
                {detail.isFeedbackLocked ? 'Unlock submissions' : 'Lock submissions'}
              </button>
            </>
          ) : null}

          {isCompleted ? (
            <button
              class="btn btn--primary"
              type="button"
              onClick={() => navigate(`/retrospectives/${this.retrospectiveId}/summary`)}
            >
              View summary
            </button>
          ) : null}
        </div>

        {!isCompleted ? (
          <div class="board-controls__invite">
            <button class="btn btn--small" type="button" disabled={this.busy} onClick={() => void this.generateInvite()}>
              {detail.invitationIsActive ? 'New invite link' : 'Generate invite link'}
            </button>
            {this.invitationLink ? (
              <div class="invite-link">
                <input
                  class="input"
                  type="text"
                  readOnly
                  aria-label="Invitation link"
                  value={this.invitationLink}
                  onFocus={(event) => (event.target as HTMLInputElement).select()}
                />
                <button class="btn btn--small" type="button" onClick={() => void this.copyInvite()}>
                  {this.copiedInvite ? 'Copied' : 'Copy'}
                </button>
                <button class="btn btn--small btn--danger" type="button" disabled={this.busy} onClick={() => void this.revokeInvite()}>
                  Revoke
                </button>
              </div>
            ) : detail.invitationIsActive ? (
              <span class="muted">Invitation active until {formatDateTime(detail.invitationExpiresAt)}</span>
            ) : null}
          </div>
        ) : null}
      </div>
    );
  }

  private renderComposer(detail: RetrospectiveDetail, hasParticipant: boolean) {
    const status = detail.status;
    const isCompleted = status === 'Completed';
    const canSubmit = hasParticipant && (status === 'Collecting' || status === 'Discussing') && !detail.isFeedbackLocked;

    if (isCompleted) {
      return (
        <div class="board-banner">
          <div>
            <strong>This retrospective is complete.</strong>
            <p class="muted">The board is read-only. View the summary when you are ready to share it.</p>
          </div>
          <button
            class="btn btn--primary"
            type="button"
            onClick={() => navigate(`/retrospectives/${this.retrospectiveId}/summary`)}
          >
            View summary
          </button>
        </div>
      );
    }

    if (status === 'Draft') {
      return (
        <div class="notice">
          This session is still a draft. {detail.isFacilitator ? 'Start the session when your team is ready.' : 'The facilitator needs to start the session before feedback can be added.'}
        </div>
      );
    }

    if (detail.isFeedbackLocked) {
      return <div class="notice">Feedback submissions are locked by the facilitator.</div>;
    }

    if (!canSubmit) {
      return <div class="notice">Join as a participant to post feedback, react and vote.</div>;
    }

    return (
      <form class="composer" onSubmit={(event) => this.submitFeedback(event)}>
        <div class="composer__categories" role="group" aria-label="Feedback category">
          {categoryOrder.map((category) => (
            <button
              class={{
                'category-tab': true,
                [`category-tab--${categoryMeta[category].className}`]: true,
                'category-tab--active': this.newFeedbackCategory === category,
              }}
              type="button"
              aria-pressed={this.newFeedbackCategory === category}
              onClick={() => (this.newFeedbackCategory = category)}
            >
              {categoryMeta[category].label}
            </button>
          ))}
        </div>
        <label class="visually-hidden" htmlFor="new-feedback">
          Feedback
        </label>
        <textarea
          class="textarea composer__input"
          id="new-feedback"
          maxLength={2000}
          placeholder="Share an observation, a win, a friction point or an idea…"
          value={this.newFeedbackContent}
          onInput={(event) => (this.newFeedbackContent = (event.target as HTMLTextAreaElement).value)}
        />
        <div class="composer__row">
          <label class="checkbox">
            <input
              type="checkbox"
              checked={this.newFeedbackAnonymous}
              onChange={(event) => (this.newFeedbackAnonymous = (event.target as HTMLInputElement).checked)}
            />
            <span>Post anonymously</span>
          </label>
          <button class="btn btn--primary" type="submit" disabled={this.busy || !this.newFeedbackContent.trim()}>
            Post feedback
          </button>
        </div>
      </form>
    );
  }

  private renderFeedbackCard(item: FeedbackItem, detail: RetrospectiveDetail, hasParticipant: boolean) {
    const status = detail.status;
    const isDiscussion = status === 'Discussing';
    const isActive = status === 'Collecting' || status === 'Discussing';
    const canReact = hasParticipant && isDiscussion;
    const canVote = hasParticipant && isDiscussion;
    const votesRemaining = Math.max(
      0,
      detail.votesPerParticipant - detail.feedback.filter((feedback) => feedback.hasVoted).length,
    );
    const isEditing = this.editingFeedbackId === item.id;
    const canEditOwn = hasParticipant && isActive && item.isOwn;
    const canDelete = hasParticipant && isActive && (item.isOwn || detail.isFacilitator || !!this.retroSession?.isFacilitator);
    const groupTitle = this.groupTitle(item.groupId);

    return (
      <article class="feedback-card" key={item.id}>
        {isEditing ? (
          <div class="feedback-edit">
            <label class="visually-hidden" htmlFor={`edit-${item.id}`}>
              Edit feedback
            </label>
            <textarea
              class="textarea"
              id={`edit-${item.id}`}
              maxLength={2000}
              value={this.editContent}
              onInput={(event) => (this.editContent = (event.target as HTMLTextAreaElement).value)}
            />
            <label class="checkbox">
              <input
                type="checkbox"
                checked={this.editAnonymous}
                onChange={(event) => (this.editAnonymous = (event.target as HTMLInputElement).checked)}
              />
              <span>Anonymous</span>
            </label>
            <div class="feedback-edit__actions">
              <button class="btn btn--primary btn--small" type="button" disabled={this.busy} onClick={() => void this.saveFeedback(item)}>
                Save
              </button>
              <button class="btn btn--small" type="button" disabled={this.busy} onClick={() => this.cancelEditFeedback()}>
                Cancel
              </button>
            </div>
          </div>
        ) : (
          <>
            <p class="feedback-card__content">{item.content}</p>
            <div class="feedback-card__meta">
              <span>{item.authorDisplayName}</span>
              {item.isAnonymous ? <span class="feedback-card__anon">anonymous</span> : null}
              {item.updatedAt ? <span class="muted">edited</span> : null}
            </div>
            {groupTitle ? <span class="group-tag">{groupTitle}</span> : null}

            <div class="feedback-card__social">
              <div class="reactions" role="group" aria-label="Reactions">
                {reactionMeta.map((reaction) => {
                  const summary = item.reactionCounts.find((entry) => entry.reactionType === reaction.type);
                  const count = summary?.count ?? 0;
                  const reacted = summary?.reactedByMe ?? false;
                  return (
                    <button
                      class={{ reaction: true, 'reaction--active': reacted }}
                      type="button"
                      title={reaction.label}
                      aria-label={`${reaction.label}${count ? ` (${count})` : ''}`}
                      aria-pressed={reacted}
                      disabled={!canReact || this.busy}
                      onClick={() => void this.toggleReaction(item, reaction.type)}
                    >
                      <span aria-hidden="true">{reaction.emoji}</span>
                      {count > 0 ? <span class="reaction__count">{count}</span> : null}
                    </button>
                  );
                })}
              </div>

              <button
                class={{ 'vote-button': true, 'vote-button--active': item.hasVoted }}
                type="button"
                title={item.hasVoted ? 'Remove vote' : votesRemaining > 0 ? 'Vote for this feedback' : 'No votes remaining'}
                aria-label={item.hasVoted ? `Remove vote (${item.voteCount})` : `Vote (${item.voteCount})`}
                aria-pressed={item.hasVoted}
                disabled={!canVote || this.busy || (!item.hasVoted && votesRemaining <= 0)}
                onClick={() => void this.toggleVote(item)}
              >
                <span aria-hidden="true">▲</span>
                {item.voteCount}
              </button>
            </div>

            {hasParticipant && isActive ? (
              <div class="feedback-card__manage">
                {isDiscussion ? (
                  <div class="move-controls">
                    <select
                      class="select select--compact"
                      aria-label="Move feedback to category"
                      disabled={this.busy}
                      onChange={(event) => void this.changeCategory(item, (event.target as HTMLSelectElement).value as FeedbackCategory)}
                    >
                      {categoryOrder.map((category) => (
                        <option value={category} selected={item.category === category}>
                          {categoryMeta[category].short}
                        </option>
                      ))}
                    </select>
                    <select
                      class="select select--compact"
                      aria-label="Assign feedback to group"
                      disabled={this.busy}
                      onChange={(event) => void this.changeGroup(item, (event.target as HTMLSelectElement).value)}
                    >
                      <option value="" selected={!item.groupId}>
                        No group
                      </option>
                      {detail.groups.map((group) => (
                        <option value={group.id} selected={item.groupId === group.id}>
                          {group.title}
                        </option>
                      ))}
                    </select>
                  </div>
                ) : null}

                <div class="feedback-card__buttons">
                  {canEditOwn ? (
                    <button class="btn btn--small" type="button" disabled={this.busy} onClick={() => this.startEditFeedback(item)}>
                      Edit
                    </button>
                  ) : null}
                  {canDelete ? (
                    <button class="btn btn--small btn--danger" type="button" disabled={this.busy} onClick={() => void this.removeFeedback(item)}>
                      Delete
                    </button>
                  ) : null}
                </div>
              </div>
            ) : null}
          </>
        )}
      </article>
    );
  }

  private renderGroups(detail: RetrospectiveDetail, hasParticipant: boolean) {
    const canManage = hasParticipant && detail.status === 'Discussing';

    return (
      <section class="panel board-side">
        <div class="panel__header">
          <h2>Groups</h2>
          <span class="badge">{detail.groups.length}</span>
        </div>
        <div class="panel__body">
          {detail.groups.length === 0 ? (
            <p class="muted">Group related feedback during the discussion stage.</p>
          ) : (
            <ul class="group-list">
              {detail.groups.map((group) => (
                <li class="group-row" key={group.id}>
                  {this.editingGroupId === group.id ? (
                    <div class="inline-form group-row__edit">
                      <label class="visually-hidden" htmlFor={`group-${group.id}`}>
                        Group title
                      </label>
                      <input
                        class="input"
                        id={`group-${group.id}`}
                        type="text"
                        maxLength={200}
                        value={this.editGroupTitle}
                        onInput={(event) => (this.editGroupTitle = (event.target as HTMLInputElement).value)}
                      />
                      <button class="btn btn--primary btn--small" type="button" disabled={this.busy} onClick={() => void this.saveGroup(group)}>
                        Save
                      </button>
                      <button class="btn btn--small" type="button" onClick={() => (this.editingGroupId = null)}>
                        Cancel
                      </button>
                    </div>
                  ) : (
                    <>
                      <div class="group-row__info">
                        <strong>{group.title}</strong>
                        <span class="muted">{this.groupCount(group.id)} feedback items</span>
                      </div>
                      {canManage ? (
                        <div class="group-row__buttons">
                          <button class="btn btn--small" type="button" onClick={() => this.startEditGroup(group)}>
                            Rename
                          </button>
                          <button class="btn btn--small btn--danger" type="button" disabled={this.busy} onClick={() => void this.removeGroup(group)}>
                            Delete
                          </button>
                        </div>
                      ) : null}
                    </>
                  )}
                </li>
              ))}
            </ul>
          )}

          {canManage ? (
            <form class="inline-form group-create" onSubmit={(event) => this.submitGroup(event)}>
              <label class="visually-hidden" htmlFor="new-group">
                New group title
              </label>
              <input
                class="input"
                id="new-group"
                type="text"
                maxLength={200}
                placeholder="New group title"
                value={this.newGroupTitle}
                onInput={(event) => (this.newGroupTitle = (event.target as HTMLInputElement).value)}
              />
              <button class="btn btn--primary" type="submit" disabled={this.busy || !this.newGroupTitle.trim()}>
                Add group
              </button>
            </form>
          ) : null}
        </div>
      </section>
    );
  }

  private renderActions(detail: RetrospectiveDetail) {
    const isFacilitator = detail.isFacilitator || !!this.retroSession?.isFacilitator;
    const canManage = isFacilitator && detail.status === 'Discussing';

    return (
      <section class="panel board-side">
        <div class="panel__header">
          <h2>Action items</h2>
          <span class="badge">{detail.actionItems.length}</span>
        </div>
        <div class="panel__body">
          {detail.actionItems.length === 0 ? (
            <p class="muted">No action items yet.</p>
          ) : (
            <ul class="action-list">
              {detail.actionItems.map((action) =>
                this.editingActionId === action.id ? (
                  <li class="action-row action-row--editing" key={action.id}>
                    <div class="action-edit">
                      <div class="field">
                        <label class="field__label" htmlFor={`action-desc-${action.id}`}>
                          Description
                        </label>
                        <input
                          class="input"
                          id={`action-desc-${action.id}`}
                          type="text"
                          maxLength={1000}
                          value={this.editActionDescription}
                          onInput={(event) => (this.editActionDescription = (event.target as HTMLInputElement).value)}
                        />
                      </div>
                      <div class="action-edit__grid">
                        <div class="field">
                          <label class="field__label" htmlFor={`action-owner-${action.id}`}>
                            Owner
                          </label>
                          <select
                            class="select"
                            id={`action-owner-${action.id}`}
                            onChange={(event) => (this.editActionAssignee = (event.target as HTMLSelectElement).value)}
                          >
                            <option value="" selected={!this.editActionAssignee}>
                              Unassigned
                            </option>
                            {detail.participants.map((participant) => (
                              <option value={participant.id} selected={this.editActionAssignee === participant.id}>
                                {participant.displayName}
                              </option>
                            ))}
                          </select>
                        </div>
                        <div class="field">
                          <label class="field__label" htmlFor={`action-due-${action.id}`}>
                            Due date
                          </label>
                          <input
                            class="input"
                            id={`action-due-${action.id}`}
                            type="date"
                            value={this.editActionDueDate}
                            onInput={(event) => (this.editActionDueDate = (event.target as HTMLInputElement).value)}
                          />
                        </div>
                        <div class="field">
                          <label class="field__label" htmlFor={`action-status-${action.id}`}>
                            Status
                          </label>
                          <select
                            class="select"
                            id={`action-status-${action.id}`}
                            onChange={(event) => (this.editActionStatus = (event.target as HTMLSelectElement).value as ActionItemStatus)}
                          >
                            <option value="Open" selected={this.editActionStatus === 'Open'}>
                              Open
                            </option>
                            <option value="InProgress" selected={this.editActionStatus === 'InProgress'}>
                              In progress
                            </option>
                            <option value="Completed" selected={this.editActionStatus === 'Completed'}>
                              Completed
                            </option>
                          </select>
                        </div>
                      </div>
                      <div class="action-row__buttons">
                        <button class="btn btn--primary btn--small" type="button" disabled={this.busy} onClick={() => void this.saveAction(action)}>
                          Save
                        </button>
                        <button class="btn btn--small" type="button" onClick={() => this.cancelEditAction()}>
                          Cancel
                        </button>
                      </div>
                    </div>
                  </li>
                ) : (
                  <li class="action-row" key={action.id}>
                    <div class="action-row__main">
                      <p>{action.description}</p>
                      <p class="muted action-row__meta">
                        {action.assignedToDisplayName ? `Owner: ${action.assignedToDisplayName}` : 'Unassigned'}
                        {action.dueDate ? ` · Due ${formatDate(action.dueDate)}` : ''} · {actionStatusLabel(action.status)}
                      </p>
                    </div>
                    {canManage ? (
                      <div class="action-row__buttons">
                        <button class="btn btn--small" type="button" onClick={() => this.startEditAction(action)}>
                          Edit
                        </button>
                        <button class="btn btn--small btn--danger" type="button" disabled={this.busy} onClick={() => void this.removeActionItem(action)}>
                          Delete
                        </button>
                      </div>
                    ) : null}
                  </li>
                ),
              )}
            </ul>
          )}

          {canManage ? (
            <form class="action-create" onSubmit={(event) => this.submitAction(event)}>
              <div class="field">
                <label class="field__label" htmlFor="new-action-desc">
                  New action item
                </label>
                <input
                  class="input"
                  id="new-action-desc"
                  type="text"
                  maxLength={1000}
                  placeholder="What will the team do next?"
                  value={this.newActionDescription}
                  onInput={(event) => (this.newActionDescription = (event.target as HTMLInputElement).value)}
                />
              </div>
              <div class="action-create__grid">
                <div class="field">
                  <label class="field__label" htmlFor="new-action-owner">
                    Owner
                  </label>
                  <select
                    class="select"
                    id="new-action-owner"
                    onChange={(event) => (this.newActionAssignee = (event.target as HTMLSelectElement).value)}
                  >
                    <option value="" selected={!this.newActionAssignee}>
                      Unassigned
                    </option>
                    {detail.participants.map((participant) => (
                      <option value={participant.id} selected={this.newActionAssignee === participant.id}>
                        {participant.displayName}
                      </option>
                    ))}
                  </select>
                </div>
                <div class="field">
                  <label class="field__label" htmlFor="new-action-due">
                    Due date
                  </label>
                  <input
                    class="input"
                    id="new-action-due"
                    type="date"
                    value={this.newActionDueDate}
                    onInput={(event) => (this.newActionDueDate = (event.target as HTMLInputElement).value)}
                  />
                </div>
                <div class="field">
                  <label class="field__label" htmlFor="new-action-feedback">
                    Related feedback
                  </label>
                  <select
                    class="select"
                    id="new-action-feedback"
                    onChange={(event) => (this.newActionFeedbackId = (event.target as HTMLSelectElement).value)}
                  >
                    <option value="" selected={!this.newActionFeedbackId}>
                      None
                    </option>
                    {detail.feedback.map((item) => (
                      <option value={item.id} selected={this.newActionFeedbackId === item.id}>
                        {item.content.length > 60 ? `${item.content.slice(0, 57)}…` : item.content}
                      </option>
                    ))}
                  </select>
                </div>
              </div>
              <button class="btn btn--primary" type="submit" disabled={this.busy || !this.newActionDescription.trim()}>
                Add action item
              </button>
            </form>
          ) : detail.status === 'Discussing' && !isFacilitator ? (
            <p class="muted action-note">The facilitator manages action items during the discussion stage.</p>
          ) : null}
        </div>
      </section>
    );
  }

  render() {
    if (this.loading) {
      return (
        <div class="page">
          <p class="muted">
            <span class="spinner" aria-hidden="true"></span> Loading retrospective…
          </p>
        </div>
      );
    }

    if (this.error || !this.detail) {
      return (
        <div class="page">
          <p class="error-banner" role="alert">
            {this.error ?? 'Retrospective not found.'}
          </p>
          <p>
            <button class="btn" type="button" onClick={() => navigate('/')}>
              Back to workspaces
            </button>
          </p>
        </div>
      );
    }

    const detail = this.detail;
    const hasParticipant = !!this.retroSession && !!this.token;
    const isFacilitator = detail.isFacilitator || !!this.retroSession?.isFacilitator;
    const currentParticipantId = detail.currentParticipantId ?? this.retroSession?.participantId ?? null;
    const votesUsed = detail.feedback.filter((item) => item.hasVoted).length;
    const votesRemaining = Math.max(0, detail.votesPerParticipant - votesUsed);

    return (
      <div class="page board-page">
        <div class="board-topline no-print">
          <button class="btn btn--ghost btn--small" type="button" onClick={() => navigate(`/teams/${detail.teamId}`)}>
            ← {detail.teamName}
          </button>
          {this.renderRealtimeStatus()}
        </div>

        <header class="panel board-header">
          <div class="board-header__title">
            <p class="eyebrow">
              {detail.workspaceName} / {detail.teamName}
            </p>
            <div class="board-header__heading">
              <h1>{detail.title}</h1>
              <span class={statusClass(detail.status)}>{statusLabel(detail.status)}</span>
            </div>
            <p class="muted board-header__meta">
              {templateLabel(detail.templateType)} · Facilitator {detail.facilitatorDisplayName}
              {detail.startsAt ? ` · Started ${formatDateTime(detail.startsAt)}` : ''}
              {detail.completedAt ? ` · Completed ${formatDateTime(detail.completedAt)}` : ''}
            </p>
          </div>

          <div class="board-header__presence">
            <div class="board-header__presence-head">
              <span class="eyebrow">In the room</span>
              <span class="badge">{detail.participants.length}</span>
              {detail.status === 'Discussing' && hasParticipant ? (
                <span class="board-header__votes">
                  Votes left: <strong>{votesRemaining}</strong> / {detail.votesPerParticipant}
                </span>
              ) : null}
            </div>
            <div class="presence">
              {detail.participants.length === 0 ? (
                <span class="muted">No one has joined yet.</span>
              ) : (
                detail.participants.map((participant) => (
                  <span
                    class={{
                      presence__chip: true,
                      'presence__chip--self': participant.id === currentParticipantId,
                    }}
                    title={`${participant.displayName}${participant.isFacilitator ? ' (facilitator)' : ''}`}
                  >
                    <span class="presence__avatar" aria-hidden="true">
                      {participant.isAnonymous ? '?' : initials(participant.displayName)}
                    </span>
                    <span>{participant.displayName}</span>
                    {participant.isFacilitator ? <span class="presence__role">facilitator</span> : null}
                  </span>
                ))
              )}
            </div>
          </div>
        </header>

        {this.actionError ? (
          <p class="error-banner no-print" role="alert">
            {this.actionError}
          </p>
        ) : null}

        <div class="no-print">{this.renderControls(detail, isFacilitator)}</div>

        <div class="no-print">{this.renderComposer(detail, hasParticipant)}</div>

        <div class="board-columns">
          {categoryOrder.map((category) => {
            const meta = categoryMeta[category];
            const items = this.feedbackFor(category);
            return (
              <section class={`board-column board-column--${meta.className}`} aria-label={meta.label}>
                <header class="board-column__header">
                  <h2>{meta.label}</h2>
                  <span class="board-column__count">{items.length}</span>
                </header>
                <div class="board-column__cards">
                  {items.length === 0 ? (
                    <p class="board-column__empty">
                      {detail.status === 'Draft' ? 'Waiting for the session to start.' : 'Nothing here yet.'}
                    </p>
                  ) : (
                    items.map((item) => this.renderFeedbackCard(item, detail, hasParticipant))
                  )}
                </div>
              </section>
            );
          })}
        </div>

        <div class="board-sides">
          {this.renderGroups(detail, hasParticipant)}
          {this.renderActions(detail)}
        </div>
      </div>
    );
  }
}

function mergeFeedbackUpdate(existing: FeedbackItem, incoming: FeedbackItem, isOwn: boolean): FeedbackItem {
  const reactedLookup = new Map(
    existing.reactionCounts.map((summary) => [summary.reactionType, summary.reactedByMe]),
  );
  const reactionCounts = incoming.reactionCounts.map((summary) => ({
    ...summary,
    reactedByMe: reactedLookup.get(summary.reactionType) ?? summary.reactedByMe,
  }));

  return {
    ...incoming,
    isOwn,
    hasVoted: existing.hasVoted,
    reactionCounts,
  };
}
