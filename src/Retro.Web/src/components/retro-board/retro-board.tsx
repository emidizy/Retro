import { Component, Prop, State, h } from '@stencil/core';
import type { HubConnection } from '@microsoft/signalr';
import type { ActionItem, ActionItemStatus } from '../../models/action-items';
import type { ReactionType } from '../../models/engagement';
import type { FeedbackCategory, FeedbackGroup, FeedbackItem } from '../../models/feedback';
import type { RetrospectiveDetail, RetroSession } from '../../models/retrospectives';
import { ApiError } from '../../services/api';
import { createAction, deleteAction, updateAction } from '../../services/action-items';
import { addReaction, addVote, removeReaction, removeVote } from '../../services/engagement';
import {
  createFeedback,
  createGroup,
  deleteFeedback,
  deleteGroup,
  moveFeedback,
  updateFeedback,
  updateGroup,
} from '../../services/feedback';
import {
  completeRetrospective,
  discussRetrospective,
  generateInvitation,
  getRetrospective,
  joinRetrospective,
  lockRetrospective,
  revokeInvitation,
  startRetrospective,
} from '../../services/retrospectives';
import { connectRetroRealtime } from '../../services/realtime';
import { getRetroSession, getSession, setRetroSession } from '../../services/session';
import { navigate } from '../../services/router';
import { categoriesForTemplate, categoryMeta, describeError } from '../../utils/format';
import {
  applyFeedbackUpsert as upsertFeedback,
  applyRealtimeEvent,
  feedbackForCategory,
  remainingVotes,
  upsertActionItem,
} from './retro-board-state';
import { renderActionsPanel } from './parts/actions-panel';
import { renderBoardControls } from './parts/board-controls';
import { renderBoardHeader } from './parts/board-header';
import { renderFeedbackCard } from './parts/feedback-card';
import { renderFeedbackComposer } from './parts/feedback-composer';
import { renderGroupsPanel } from './parts/groups-panel';
import { renderRealtimeStatus } from './parts/realtime-status';
import type { RealtimeStatus } from './parts/realtime-status';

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

  @State() private realtimeStatus: RealtimeStatus = 'connecting';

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
    const categories = categoriesForTemplate(detail.templateType);
    if (!categories.includes(this.newFeedbackCategory)) {
      this.newFeedbackCategory = categories[0];
    }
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
    if (this.destroyed || !this.detail) {
      return;
    }

    const next = applyRealtimeEvent(
      {
        detail: this.detail,
        ownFeedbackIds: this.ownFeedbackIds,
        currentParticipantId: this.detail.currentParticipantId ?? this.retroSession?.participantId ?? null,
      },
      event,
      payload,
    );
    this.detail = next.detail;
    this.ownFeedbackIds = next.ownFeedbackIds;
  }

  private applyFeedbackUpsert(incoming: FeedbackItem): void {
    if (!this.detail) {
      return;
    }

    const updated = upsertFeedback(this.detail, this.ownFeedbackIds, incoming);
    this.detail = updated.detail;
    this.ownFeedbackIds = updated.ownFeedbackIds;
  }

  private upsertAction(action: ActionItem): void {
    if (!this.detail) {
      return;
    }

    this.detail = upsertActionItem(this.detail, action);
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

  private cancelEditGroup(): void {
    this.editingGroupId = null;
    this.editGroupTitle = '';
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
    const votesRemaining = remainingVotes(detail);
    const categories = categoriesForTemplate(detail.templateType);
    const viewSummary = () => navigate(`/retrospectives/${this.retrospectiveId}/summary`);

    return (
      <div class="page board-page">
        <div class="board-topline no-print">
          <button class="btn btn--ghost btn--small" type="button" onClick={() => navigate(`/teams/${detail.teamId}`)}>
            ← {detail.teamName}
          </button>
          {renderRealtimeStatus(this.realtimeStatus)}
        </div>

        {renderBoardHeader({ detail, hasParticipant, currentParticipantId, votesRemaining })}

        {this.actionError ? (
          <p class="error-banner no-print" role="alert">
            {this.actionError}
          </p>
        ) : null}

        <div class="no-print">
          {renderBoardControls({
            detail,
            isFacilitator,
            busy: this.busy,
            invitationLink: this.invitationLink,
            copiedInvite: this.copiedInvite,
            onTransition: (kind) => {
              void this.transition(kind);
            },
            onToggleLock: () => {
              void this.toggleLock();
            },
            onGenerateInvite: () => {
              void this.generateInvite();
            },
            onCopyInvite: () => {
              void this.copyInvite();
            },
            onRevokeInvite: () => {
              void this.revokeInvite();
            },
            onViewSummary: viewSummary,
          })}
        </div>

        <div class="no-print">
          {renderFeedbackComposer({
            detail,
            hasParticipant,
            busy: this.busy,
            categories,
            category: this.newFeedbackCategory,
            content: this.newFeedbackContent,
            anonymous: this.newFeedbackAnonymous,
            onCategoryChange: (category) => {
              this.newFeedbackCategory = category;
            },
            onContentChange: (value) => {
              this.newFeedbackContent = value;
            },
            onAnonymousChange: (checked) => {
              this.newFeedbackAnonymous = checked;
            },
            onSubmit: (event) => {
              void this.submitFeedback(event);
            },
            onViewSummary: viewSummary,
          })}
        </div>

        <div class={{ 'board-columns': true, 'board-columns--four': categories.length >= 4 }}>
          {categories.map((category) => {
            const meta = categoryMeta[category];
            const items = feedbackForCategory(detail, category);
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
                    items.map((item) =>
                      renderFeedbackCard({
                        item,
                        detail,
                        hasParticipant,
                        isFacilitator,
                        busy: this.busy,
                        categories,
                        editing: this.editingFeedbackId === item.id,
                        editContent: this.editContent,
                        editAnonymous: this.editAnonymous,
                        votesRemaining,
                        onStartEdit: (target) => {
                          this.startEditFeedback(target);
                        },
                        onCancelEdit: () => {
                          this.cancelEditFeedback();
                        },
                        onEditContentChange: (value) => {
                          this.editContent = value;
                        },
                        onEditAnonymousChange: (checked) => {
                          this.editAnonymous = checked;
                        },
                        onSave: (target) => {
                          void this.saveFeedback(target);
                        },
                        onDelete: (target) => {
                          void this.removeFeedback(target);
                        },
                        onChangeCategory: (target, nextCategory) => {
                          void this.changeCategory(target, nextCategory);
                        },
                        onChangeGroup: (target, groupId) => {
                          void this.changeGroup(target, groupId);
                        },
                        onToggleReaction: (target, reactionType) => {
                          void this.toggleReaction(target, reactionType);
                        },
                        onToggleVote: (target) => {
                          void this.toggleVote(target);
                        },
                      }),
                    )
                  )}
                </div>
              </section>
            );
          })}
        </div>

        <div class="board-sides">
          {renderGroupsPanel({
            detail,
            hasParticipant,
            busy: this.busy,
            newGroupTitle: this.newGroupTitle,
            editingGroupId: this.editingGroupId,
            editGroupTitle: this.editGroupTitle,
            onNewGroupTitleChange: (value) => {
              this.newGroupTitle = value;
            },
            onEditGroupTitleChange: (value) => {
              this.editGroupTitle = value;
            },
            onSubmit: (event) => {
              void this.submitGroup(event);
            },
            onStartEdit: (group) => {
              this.startEditGroup(group);
            },
            onCancelEdit: () => {
              this.cancelEditGroup();
            },
            onSave: (group) => {
              void this.saveGroup(group);
            },
            onDelete: (group) => {
              void this.removeGroup(group);
            },
          })}
          {renderActionsPanel({
            detail,
            isFacilitator,
            busy: this.busy,
            newDescription: this.newActionDescription,
            newAssignee: this.newActionAssignee,
            newDueDate: this.newActionDueDate,
            newFeedbackId: this.newActionFeedbackId,
            editingActionId: this.editingActionId,
            editDescription: this.editActionDescription,
            editAssignee: this.editActionAssignee,
            editDueDate: this.editActionDueDate,
            editStatus: this.editActionStatus,
            onNewDescriptionChange: (value) => {
              this.newActionDescription = value;
            },
            onNewAssigneeChange: (value) => {
              this.newActionAssignee = value;
            },
            onNewDueDateChange: (value) => {
              this.newActionDueDate = value;
            },
            onNewFeedbackIdChange: (value) => {
              this.newActionFeedbackId = value;
            },
            onStartEdit: (action) => {
              this.startEditAction(action);
            },
            onCancelEdit: () => {
              this.cancelEditAction();
            },
            onEditDescriptionChange: (value) => {
              this.editActionDescription = value;
            },
            onEditAssigneeChange: (value) => {
              this.editActionAssignee = value;
            },
            onEditDueDateChange: (value) => {
              this.editActionDueDate = value;
            },
            onEditStatusChange: (value) => {
              this.editActionStatus = value;
            },
            onSubmit: (event) => {
              void this.submitAction(event);
            },
            onSave: (action) => {
              void this.saveAction(action);
            },
            onDelete: (action) => {
              void this.removeActionItem(action);
            },
          })}
        </div>
      </div>
    );
  }
}
