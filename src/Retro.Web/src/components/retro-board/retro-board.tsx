import { Component, Element as HostElement, Prop, State, h } from '@stencil/core';
import type { HubConnection } from '@microsoft/signalr';
import type { ActionItem, ActionItemStatus } from '../../models/action-items';
import type { ReactionType } from '../../models/engagement';
import type { FeedbackDraft } from '../../models/drafts';
import type { FeedbackGroup, FeedbackItem } from '../../models/feedback';
import type { RetrospectiveColumn, RetrospectiveDetail, RetroSession, ReviewFilterType, ReviewState } from '../../models/retrospectives';
import { ApiError } from '../../services/api';
import { createAction, deleteAction, updateAction } from '../../services/action-items';
import { confirmAction } from '../../services/confirm';
import { createColumn, deleteColumn, reorderColumns, updateColumn } from '../../services/columns';
import { createDraft, deleteDraft, listDrafts, publishAllDrafts, publishDraft, updateDraft } from '../../services/drafts';
import { addReaction, addVote, removeReaction, removeVote } from '../../services/engagement';
import {
  createFeedback,
  deleteFeedback,
  deleteGroup,
  groupFeedbackWith,
  moveFeedback,
  setFeedbackPrivacy,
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
  nextIceBreakerSpeaker,
  nextIceBreakerTopic,
  revokeInvitation,
  startIceBreaker,
  startRetrospective,
  updateRetrospective,
  updateReviewState,
} from '../../services/retrospectives';
import type { UpdateReviewStateRequest } from '../../services/retrospectives';
import { connectRetroRealtime } from '../../services/realtime';
import { getRetroSession, getSession, setRetroSession } from '../../services/session';
import { navigate } from '../../services/router';
import { columnAccent, describeError } from '../../utils/format';
import {
  applyFeedbackUpsert as upsertFeedback,
  applyRealtimeEvent,
  applyReviewFilter,
  columnBoardEntries,
  focusQueue,
  focusSlideHasAnonymous,
  focusSlideOwners,
  inactiveReviewState,
  normalizeIceBreakerState,
  normalizeReviewState,
  orderedColumns,
  remainingVotes,
  reviewAnonymousCount,
  reviewFilterParticipants,
  reviewItemIsSpeaking,
  reviewSpeakerCandidates,
  reviewVisibleFeedback,
  upsertActionItem,
} from './retro-board-state';
import { renderActionsPanel } from './parts/actions-panel';
import { renderBoardControls } from './parts/board-controls';
import { renderBoardHeader } from './parts/board-header';
import { renderBoardSettings } from './parts/board-settings';
import { renderDraftsPanel } from './parts/drafts-panel';
import { renderFeedbackCard } from './parts/feedback-card';
import { renderFeedbackComposer } from './parts/feedback-composer';
import { renderFeedbackStack } from './parts/feedback-stack';
import { renderFocusStage } from './parts/focus-stage';
import { renderIceBreaker } from './parts/ice-breaker';
import { renderRealtimeStatus } from './parts/realtime-status';
import type { RealtimeStatus } from './parts/realtime-status';
import { renderReviewBar } from './parts/review-bar';

@Component({
  tag: 'retro-board',
  styleUrl: 'retro-board.css',
  shadow: false,
})
export class RetroBoard {
  @HostElement() host!: HTMLElement;

  @Prop() retrospectiveId!: string;

  @State() private detail: RetrospectiveDetail | null = null;

  @State() private retroSession: RetroSession | null = null;

  @State() private loading = true;

  @State() private busy = false;

  @State() private error: string | null = null;

  @State() private actionError: string | null = null;

  @State() private realtimeStatus: RealtimeStatus = 'connecting';

  @State() private newFeedbackColumnId = '';

  @State() private newFeedbackContent = '';

  @State() private newFeedbackAnonymous = false;

  @State() private newFeedbackPrivate = false;

  @State() private editingFeedbackId: string | null = null;

  @State() private editContent = '';

  @State() private editAnonymous = false;

  @State() private editingGroupId: string | null = null;

  @State() private editGroupTitle = '';

  @State() private expandedGroupIds: string[] = [];

  @State() private openStackMenuId: string | null = null;

  @State() private openCardMenuId: string | null = null;

  @State() private settingsOpen = false;

  @State() private votesDraft = '';

  @State() private settingsError: string | null = null;

  @State() private spokenParticipantIds: string[] = [];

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

  @State() private addingColumn = false;

  @State() private newColumnTitle = '';

  @State() private editingColumnId: string | null = null;

  @State() private editColumnTitle = '';

  @State() private openColumnMenuId: string | null = null;

  @State() private draggingColumnId: string | null = null;

  @State() private drafts: FeedbackDraft[] = [];

  @State() private editingDraftId: string | null = null;

  @State() private editDraftContent = '';

  @State() private editDraftColumnId = '';

  @State() private editDraftAnonymous = false;

  @State() private editDraftPrivate = false;

  private connection: HubConnection | null = null;

  private token: string | null = null;

  private ownFeedbackIds = new Set<string>();

  private destroyed = false;

  private columnDrag: { columnId: string; pointerId: number; initialOrder: string[] } | null = null;

  private cardDrag: {
    cardId: string;
    pointerId: number;
    startX: number;
    startY: number;
    ghost: HTMLDivElement | null;
    active: boolean;
    grabOffsetX: number;
    grabOffsetY: number;
    dropTarget: { type: 'card' | 'stack' | 'column'; id: string } | null;
  } | null = null;

  private pendingFlip: Map<string, DOMRect> | null = null;

  private pendingCardFlip: Map<string, DOMRect> | null = null;

  private dragAutoScrollFrame: number | null = null;

  private dragPointerX = 0;

  private dragPointerY = 0;

  private pendingFocusColumnId: string | null = null;

  private pendingFocusGroupId: string | null = null;

  async connectedCallback() {
    await this.initialize();
  }

  componentDidLoad() {
    window.addEventListener('pointerdown', this.onDocumentPointerDown);
    window.addEventListener('keydown', this.onDocumentKeyDown);
  }

  componentDidRender() {
    if (this.pendingFlip) {
      const previous = this.pendingFlip;
      this.pendingFlip = null;
      this.playFlip(previous);
    }

    if (this.pendingCardFlip) {
      const previous = this.pendingCardFlip;
      this.pendingCardFlip = null;
      this.playCardFlip(previous);
    }

    if (this.pendingFocusColumnId) {
      const columnId = this.pendingFocusColumnId;
      this.pendingFocusColumnId = null;
      this.getColumnGrip(columnId)?.focus({ preventScroll: true });
    }

    if (this.pendingFocusGroupId) {
      const groupId = this.pendingFocusGroupId;
      this.pendingFocusGroupId = null;
      const input =
        this.host.querySelector<HTMLInputElement>(`#focus-group-title-${groupId}`) ??
        this.host.querySelector<HTMLInputElement>(`#stack-title-${groupId}`);
      input?.focus({ preventScroll: true });
      input?.select();
    }

    if (this.detail && normalizeReviewState(this.detail.reviewState).focusActive) {
      const stage = this.host.querySelector<HTMLElement>('.focus-stage');
      if (stage && !stage.contains(document.activeElement)) {
        stage.focus({ preventScroll: true });
      }
    }
  }

  disconnectedCallback() {
    this.destroyed = true;
    this.removeColumnDragListeners();
    this.cancelCardDrag();
    window.removeEventListener('pointerdown', this.onDocumentPointerDown);
    window.removeEventListener('keydown', this.onDocumentKeyDown);
    void this.connection?.stop();
    this.connection = null;
  }

  private async initialize(): Promise<void> {
    this.loading = true;
    this.error = null;
    try {
      let session = getRetroSession(this.retrospectiveId);
      let token = session?.token ?? null;
      const existingUserSession = getSession();

      if (session && existingUserSession && !session.signedIn) {
        session = { ...session, signedIn: true };
        setRetroSession(this.retrospectiveId, session);
      }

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
            signedIn: true,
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
    this.detail = { ...detail, iceBreaker: normalizeIceBreakerState(detail.iceBreaker) };
    this.ownFeedbackIds = new Set(detail.feedback.filter((item) => item.isOwn).map((item) => item.id));
    if (!normalizeReviewState(detail.reviewState).active || detail.status !== 'Discussing') {
      this.spokenParticipantIds = [];
    }
    this.ensureSelectedColumn(detail);
    await this.reloadDrafts();
  }

  private async reloadDrafts(): Promise<void> {
    if (!this.token || !this.retroSession) {
      this.drafts = [];
      return;
    }

    try {
      this.drafts = await listDrafts(this.retrospectiveId, this.token);
    } catch (error) {
      this.drafts = [];
      this.actionError = describeError(error, 'Could not load your private drafts.');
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
    if (
      (event === 'ReviewStateChanged' && !normalizeReviewState(next.detail.reviewState).active) ||
      (event === 'RetrospectiveStatusChanged' && next.detail.status !== 'Discussing')
    ) {
      this.spokenParticipantIds = [];
    }
    this.ensureSelectedColumn(next.detail);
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
    const columnId = this.detail ? this.selectedColumnId(this.detail) : '';
    if (!content || !columnId || !this.token) {
      return;
    }

    await this.run(async () => {
      const created = await createFeedback(
        this.retrospectiveId,
        content,
        columnId,
        this.newFeedbackAnonymous,
        this.newFeedbackPrivate,
        this.token!,
      );
      this.ownFeedbackIds.add(created.id);
      this.applyFeedbackUpsert(created);
      this.newFeedbackContent = '';
      this.newFeedbackAnonymous = false;
      this.newFeedbackPrivate = false;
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
    if (
      !this.token ||
      !(await confirmAction({
        message: 'Delete this feedback item?',
        confirmLabel: 'Delete',
        danger: true,
      }))
    ) {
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

  private async toggleFeedbackPrivacy(item: FeedbackItem): Promise<void> {
    if (!this.token || !item.isOwn) {
      return;
    }

    await this.run(async () => {
      const updated = await setFeedbackPrivacy(item.id, !item.isPrivate, this.token!);
      this.applyFeedbackUpsert(updated);
    }, 'Could not update feedback privacy.');
  }

  private getCardElement(cardId: string): HTMLElement | null {
    return this.host.querySelector<HTMLElement>(`.feedback-card[data-card-id="${cardId}"]`);
  }

  private removeCardDragListeners(): void {
    window.removeEventListener('pointermove', this.onCardPointerMove);
    window.removeEventListener('pointerup', this.onCardPointerUp);
    window.removeEventListener('pointercancel', this.onCardPointerUp);
  }

  private clearCardDropHighlight(drag = this.cardDrag): void {
    this.host
      .querySelectorAll(
        '.feedback-card--drop-target, .feedback-stack--drop-target, .board-column--drop-target',
      )
      .forEach((element) =>
        element.classList.remove(
          'feedback-card--drop-target',
          'feedback-stack--drop-target',
          'board-column--drop-target',
        ),
      );
    if (drag) {
      drag.dropTarget = null;
    }
  }

  private startCardDrag(event: PointerEvent): void {
    const drag = this.cardDrag;
    if (!drag || drag.active) {
      return;
    }

    const sourceEl = this.getCardElement(drag.cardId);
    if (!sourceEl) {
      return;
    }

    drag.active = true;
    sourceEl.classList.add('feedback-card--drag-source');
    document.body.classList.add('is-dragging-card');

    const rect = sourceEl.getBoundingClientRect();
    const ghost = document.createElement('div');
    ghost.className = 'card-drag-ghost';
    ghost.setAttribute('aria-hidden', 'true');
    ghost.style.width = `${rect.width}px`;
    ghost.style.left = `${rect.left}px`;
    ghost.style.top = `${rect.top}px`;

    const clone = sourceEl.cloneNode(true) as HTMLElement;
    clone.classList.remove('feedback-card--drag-source', 'feedback-card--drop-target', 'feedback-card--draggable');
    clone.removeAttribute('data-card-id');
    clone.querySelectorAll('[id]').forEach((element) => element.removeAttribute('id'));
    clone.querySelectorAll('button, a, input, select, textarea, label').forEach((element) => {
      element.setAttribute('tabindex', '-1');
      element.setAttribute('aria-hidden', 'true');
    });
    ghost.appendChild(clone);
    document.body.appendChild(ghost);

    drag.ghost = ghost;
    drag.grabOffsetX = drag.startX - rect.left;
    drag.grabOffsetY = drag.startY - rect.top;
    this.dragPointerX = event.clientX;
    this.dragPointerY = event.clientY;
    this.startCardDragAutoScroll();
    if (event.cancelable) {
      event.preventDefault();
    }
  }

  private startCardDragAutoScroll(): void {
    if (this.dragAutoScrollFrame !== null) {
      return;
    }

    const step = () => {
      const drag = this.cardDrag;
      if (!drag?.active) {
        this.dragAutoScrollFrame = null;
        return;
      }

      const edge = 80;
      const maxSpeed = 14;
      const y = this.dragPointerY;
      const x = this.dragPointerX;
      let deltaY = 0;
      if (y < edge) {
        deltaY = -Math.max(2, Math.round(((edge - y) / edge) * maxSpeed));
      } else if (y > window.innerHeight - edge) {
        deltaY = Math.max(2, Math.round(((y - (window.innerHeight - edge)) / edge) * maxSpeed));
      }

      if (deltaY !== 0) {
        window.scrollBy(0, deltaY);
      }

      const boardColumns = this.host.querySelector<HTMLElement>('.board-columns');
      if (boardColumns) {
        const rect = boardColumns.getBoundingClientRect();
        if (x > rect.left && x < rect.right && x < edge) {
          boardColumns.scrollLeft -= Math.max(2, Math.round(((edge - x) / edge) * maxSpeed));
        } else if (x > rect.left && x < rect.right && x > window.innerWidth - edge) {
          boardColumns.scrollLeft += Math.max(2, Math.round(((x - (window.innerWidth - edge)) / edge) * maxSpeed));
        }
      }

      this.updateCardDropTarget(x, y);
      this.dragAutoScrollFrame = window.requestAnimationFrame(step);
    };

    this.dragAutoScrollFrame = window.requestAnimationFrame(step);
  }

  private onCardPointerDown(item: FeedbackItem, event: PointerEvent): void {
    if (event.button !== 0 || this.busy || !this.token || !this.detail || this.detail.status !== 'Discussing') {
      return;
    }

    const target = event.target instanceof Element ? event.target : null;
    if (target?.closest('button, a, input, select, textarea, label, form')) {
      return;
    }

    if (this.editingFeedbackId === item.id || this.cardDrag) {
      return;
    }

    const cardEl = event.currentTarget instanceof HTMLElement ? event.currentTarget : null;
    if (!cardEl) {
      return;
    }

    this.removeCardDragListeners();
    this.cardDrag = {
      cardId: item.id,
      pointerId: event.pointerId,
      startX: event.clientX,
      startY: event.clientY,
      ghost: null,
      active: false,
      grabOffsetX: 0,
      grabOffsetY: 0,
      dropTarget: null,
    };
    cardEl.setPointerCapture?.(event.pointerId);
    window.addEventListener('pointermove', this.onCardPointerMove);
    window.addEventListener('pointerup', this.onCardPointerUp);
    window.addEventListener('pointercancel', this.onCardPointerUp);
  }

  private readonly onCardPointerMove = (event: PointerEvent): void => {
    const drag = this.cardDrag;
    if (!drag || event.pointerId !== drag.pointerId) {
      return;
    }

    if (!drag.active) {
      const distance = Math.hypot(event.clientX - drag.startX, event.clientY - drag.startY);
      if (distance < 6) {
        return;
      }

      this.startCardDrag(event);
    }

    if (!drag.active || !drag.ghost) {
      return;
    }

    this.dragPointerX = event.clientX;
    this.dragPointerY = event.clientY;

    if (event.cancelable) {
      event.preventDefault();
    }

    const dx = Math.round(event.clientX - drag.startX);
    const dy = Math.round(event.clientY - drag.startY);
    drag.ghost.style.transform = `translate(${dx}px, ${dy}px) rotate(1.2deg) scale(1.02)`;
    this.updateCardDropTarget(event.clientX, event.clientY);
  };

  private updateCardDropTarget(clientX: number, clientY: number): void {
    const drag = this.cardDrag;
    if (!drag?.active) {
      return;
    }

    this.clearCardDropHighlight(drag);
    const elements = document.elementsFromPoint(clientX, clientY);
    const cardTarget = elements
      .map((element) => element.closest<HTMLElement>('.feedback-card'))
      .find(
        (element): element is HTMLElement =>
          !!element && !!element.dataset.cardId && element.dataset.cardId !== drag.cardId,
      );
    if (cardTarget?.dataset.cardId) {
      cardTarget.classList.add('feedback-card--drop-target');
      drag.dropTarget = { type: 'card', id: cardTarget.dataset.cardId };
      return;
    }

    const stackTarget = elements
      .map((element) => element.closest<HTMLElement>('.feedback-stack'))
      .find((element): element is HTMLElement => !!element && !!element.dataset.groupId);
    if (stackTarget?.dataset.groupId) {
      stackTarget.classList.add('feedback-stack--drop-target');
      drag.dropTarget = { type: 'stack', id: stackTarget.dataset.groupId };
      return;
    }

    const columnTarget = elements
      .map((element) => element.closest<HTMLElement>('.board-column'))
      .find((element): element is HTMLElement => !!element && !!element.dataset.columnId);
    if (columnTarget?.dataset.columnId) {
      columnTarget.classList.add('board-column--drop-target');
      drag.dropTarget = { type: 'column', id: columnTarget.dataset.columnId };
    }
  }

  private cleanupCardDrag(drag: NonNullable<RetroBoard['cardDrag']>): void {
    this.removeCardDragListeners();
    if (this.dragAutoScrollFrame !== null) {
      window.cancelAnimationFrame(this.dragAutoScrollFrame);
      this.dragAutoScrollFrame = null;
    }

    this.clearCardDropHighlight(drag);
    drag.ghost?.remove();
    document.body.classList.remove('is-dragging-card');
    this.host
      .querySelectorAll('.feedback-card--drag-source')
      .forEach((element) => element.classList.remove('feedback-card--drag-source'));
    if (this.cardDrag === drag) {
      this.cardDrag = null;
    }
  }

  private cancelCardDrag(): void {
    if (this.cardDrag) {
      this.cleanupCardDrag(this.cardDrag);
    }
  }

  private readonly onCardPointerUp = (event: PointerEvent): void => {
    const drag = this.cardDrag;
    if (!drag || event.pointerId !== drag.pointerId) {
      return;
    }

    const active = drag.active;
    const cardId = drag.cardId;
    const target = drag.dropTarget;
    this.cleanupCardDrag(drag);
    if (!active || !target) {
      return;
    }

    const card = this.detail?.feedback.find((item) => item.id === cardId);
    if (!card) {
      return;
    }

    if (target.type === 'card') {
      if (target.id !== card.id) {
        void this.groupWith(card, target.id);
      }
      return;
    }

    if (target.type === 'stack') {
      const group = this.detail?.groups.find((entry) => entry.id === target.id);
      if (group && (card.groupId !== group.id || card.columnId !== group.columnId)) {
        void this.changeGroup(card, group.id);
      }
      return;
    }

    if (card.columnId !== target.id || card.groupId) {
      void this.moveCardToColumn(card, target.id);
    }
  };

  private activeGroupSize(groupId?: string | null): number {
    return groupId && this.detail ? this.detail.feedback.filter((item) => item.groupId === groupId).length : 0;
  }

  private applyGroupDissolved(groupId: string): void {
    if (!this.detail) {
      return;
    }

    this.detail = {
      ...this.detail,
      groups: this.detail.groups.filter((group) => group.id !== groupId),
      feedback: this.detail.feedback.map((item) => (item.groupId === groupId ? { ...item, groupId: null } : item)),
    };
    this.expandedGroupIds = this.expandedGroupIds.filter((id) => id !== groupId);
    if (this.openStackMenuId === groupId) {
      this.openStackMenuId = null;
    }

    if (this.editingGroupId === groupId) {
      this.editingGroupId = null;
      this.editGroupTitle = '';
    }
  }

  private async moveCardToColumn(item: FeedbackItem, columnId: string): Promise<void> {
    if (!this.token) {
      return;
    }

    const previousGroupId = item.groupId;
    const previousGroupSize = this.activeGroupSize(previousGroupId);
    await this.run(async () => {
      this.pendingCardFlip = this.captureCardRects();
      const updated = await moveFeedback(item.id, { columnId, removeFromGroup: true }, this.token!);
      this.applyFeedbackUpsert(updated);
      if (previousGroupId && previousGroupSize <= 2 && !updated.groupId) {
        this.applyGroupDissolved(previousGroupId);
      }
    }, 'Could not move the feedback.');
  }

  private async changeColumn(item: FeedbackItem, columnId: string): Promise<void> {
    if (!this.token || columnId === item.columnId) {
      return;
    }

    const previousGroupId = item.groupId;
    const previousGroupSize = this.activeGroupSize(previousGroupId);
    await this.run(async () => {
      this.pendingCardFlip = this.captureCardRects();
      const updated = await moveFeedback(item.id, { columnId }, this.token!);
      this.applyFeedbackUpsert(updated);
      if (previousGroupId && previousGroupSize <= 2 && !updated.groupId) {
        this.applyGroupDissolved(previousGroupId);
      }
      this.openCardMenuId = null;
    }, 'Could not move the feedback.');
  }

  private selectedColumnId(detail: RetrospectiveDetail): string {
    const columns = orderedColumns(detail.columns ?? []);
    return columns.some((column) => column.id === this.newFeedbackColumnId)
      ? this.newFeedbackColumnId
      : columns[0]?.id ?? '';
  }

  private ensureSelectedColumn(detail: RetrospectiveDetail): void {
    this.newFeedbackColumnId = this.selectedColumnId(detail);
  }

  private startAddColumn(): void {
    this.addingColumn = true;
    this.newColumnTitle = '';
    this.openColumnMenuId = null;
    this.editingColumnId = null;
    this.actionError = null;
  }

  private cancelAddColumn(): void {
    this.addingColumn = false;
    this.newColumnTitle = '';
  }

  private async submitColumn(event: Event): Promise<void> {
    event.preventDefault();
    const title = this.newColumnTitle.trim();
    if (!title || !this.token) {
      return;
    }

    await this.run(async () => {
      const created = await createColumn(this.retrospectiveId, title, this.token!);
      if (this.detail) {
        const exists = this.detail.columns.some((column) => column.id === created.id);
        this.detail = {
          ...this.detail,
          columns: orderedColumns(
            exists
              ? this.detail.columns.map((column) => (column.id === created.id ? created : column))
              : [...this.detail.columns, created],
          ),
        };
      }
      this.newFeedbackColumnId = created.id;
      this.addingColumn = false;
      this.newColumnTitle = '';
    }, 'Could not add the tab.');
  }

  private startEditColumn(column: RetrospectiveColumn): void {
    this.editingColumnId = column.id;
    this.editColumnTitle = column.title;
    this.openColumnMenuId = null;
    this.actionError = null;
  }

  private cancelEditColumn(): void {
    this.editingColumnId = null;
    this.editColumnTitle = '';
  }

  private async submitColumnRename(event: Event, column: RetrospectiveColumn): Promise<void> {
    event.preventDefault();
    const title = this.editColumnTitle.trim();
    if (!title || !this.token) {
      return;
    }

    if (title === column.title) {
      this.cancelEditColumn();
      return;
    }

    await this.run(async () => {
      const updated = await updateColumn(column.id, title, this.token!);
      if (this.detail) {
        this.detail = {
          ...this.detail,
          columns: orderedColumns(
            this.detail.columns.map((entry) => (entry.id === updated.id ? updated : entry)),
          ),
        };
      }
      this.cancelEditColumn();
    }, 'Could not rename the tab.');
  }

  private async removeColumn(column: RetrospectiveColumn): Promise<void> {
    this.openColumnMenuId = null;
    if (!this.token) {
      return;
    }

    const count = this.detail?.feedback.filter((item) => item.columnId === column.id).length ?? 0;
    if (count > 0) {
      this.actionError = `This tab still has ${count} card${count === 1 ? '' : 's'}. Move them manually before deleting the tab.`;
      return;
    }

    if (
      !(await confirmAction({
        message: `Delete the tab "${column.title}"?`,
        confirmLabel: 'Delete',
        danger: true,
      }))
    ) {
      return;
    }

    await this.run(async () => {
      await deleteColumn(column.id, this.token!);
      if (this.detail) {
        const remaining = this.detail.columns.filter((entry) => entry.id !== column.id);
        this.detail = {
          ...this.detail,
          columns: remaining.map((entry, index) => ({ ...entry, position: index })),
          feedback: this.detail.feedback.filter((item) => item.columnId !== column.id),
        };
        this.ensureSelectedColumn(this.detail);
      }
      await this.reloadDrafts();
    }, 'Could not delete the tab.');
  }

  private toggleColumnMenu(columnId: string, event: Event): void {
    event.stopPropagation();
    this.openColumnMenuId = this.openColumnMenuId === columnId ? null : columnId;
    this.openStackMenuId = null;
    this.openCardMenuId = null;
    this.editingColumnId = null;
  }

  private toggleStackMenu(groupId: string, event: Event): void {
    event.stopPropagation();
    this.openStackMenuId = this.openStackMenuId === groupId ? null : groupId;
    this.openColumnMenuId = null;
    this.openCardMenuId = null;
  }

  private toggleCardMenu(item: FeedbackItem, event: Event): void {
    event.stopPropagation();
    this.openCardMenuId = this.openCardMenuId === item.id ? null : item.id;
    this.openColumnMenuId = null;
    this.openStackMenuId = null;
  }

  private toggleGroupExpanded(groupId: string): void {
    this.expandedGroupIds = this.expandedGroupIds.includes(groupId)
      ? this.expandedGroupIds.filter((id) => id !== groupId)
      : [...this.expandedGroupIds, groupId];
  }

  private readonly onDocumentPointerDown = (event: PointerEvent): void => {
    if (!(event.target instanceof Element)) {
      return;
    }

    if (
      this.openColumnMenuId &&
      !event.target.closest('.board-column__menu') &&
      !event.target.closest('.column-menu-button')
    ) {
      this.openColumnMenuId = null;
    }

    if (
      this.openStackMenuId &&
      !event.target.closest('.feedback-stack__menu') &&
      !event.target.closest('.feedback-stack__menu-button')
    ) {
      this.openStackMenuId = null;
    }

    if (
      this.openCardMenuId &&
      !event.target.closest('.feedback-card__menu') &&
      !event.target.closest('.feedback-card__menu-button')
    ) {
      this.openCardMenuId = null;
    }

    if (this.settingsOpen && !event.target.closest('.board-settings')) {
      this.settingsOpen = false;
    }
  };

  private readonly toggleSettings = (event: Event): void => {
    event.stopPropagation();
    this.settingsOpen = !this.settingsOpen;
    if (this.settingsOpen) {
      this.votesDraft = String(this.detail?.votesPerParticipant ?? 3);
      this.settingsError = null;
      this.openColumnMenuId = null;
      this.openStackMenuId = null;
      this.openCardMenuId = null;
    }
  };

  private readonly onVotesDraftChange = (value: string): void => {
    this.votesDraft = value;
    if (this.settingsError) {
      this.settingsError = null;
    }
  };

  private async saveVotes(event: Event): Promise<void> {
    event.preventDefault();
    if (!this.token || !this.detail) {
      return;
    }

    const raw = this.votesDraft.trim();
    const value = Number(raw);
    if (!raw || !Number.isInteger(value) || value < 1 || value > 50) {
      this.settingsError = 'Votes per participant must be a whole number between 1 and 50.';
      return;
    }

    this.settingsError = null;
    await this.run(async () => {
      const updated = await updateRetrospective(
        this.retrospectiveId,
        { votesPerParticipant: value },
        this.token!,
      );
      if (this.detail) {
        this.detail = {
          ...this.detail,
          votesPerParticipant: updated.votesPerParticipant,
          votesRemaining: Math.max(0, updated.votesPerParticipant - this.detail.votesUsed),
        };
      }
      this.votesDraft = String(updated.votesPerParticipant);
    }, 'Could not update the session settings.');
  }

  private isFacilitatorSession(): boolean {
    return !!this.detail?.isFacilitator || !!this.retroSession?.isFacilitator;
  }

  private reviewRequest(
    state: ReviewState,
    speakerParticipantId: string | null,
    focusActive: boolean,
    focusEntryKey: string | null,
  ): UpdateReviewStateRequest {
    return {
      active: true,
      filter: state.filter,
      filterParticipantId: state.filter === 'Participant' ? state.filterParticipantId ?? null : null,
      speakerParticipantId,
      focusActive,
      focusEntryKey,
    };
  }

  private currentFocusContext() {
    if (!this.detail) {
      return null;
    }

    const reviewState = normalizeReviewState(this.detail.reviewState);
    const queue = focusQueue({ ...this.detail, reviewState });
    const slide = queue.find((entry) => entry.key === reviewState.focusEntryKey) ?? null;
    return { reviewState, queue, slide };
  }

  private async updateReview(
    request: UpdateReviewStateRequest,
    options: { clearSpoken?: boolean; fallback?: string } = {},
  ): Promise<void> {
    if (!this.token) {
      return;
    }

    await this.run(async () => {
      const updated = await updateReviewState(this.retrospectiveId, request, this.token!);
      const reviewState = normalizeReviewState(updated);
      if (this.detail) {
        this.detail = { ...this.detail, reviewState };
      }
      if (options.clearSpoken || !reviewState.active) {
        this.spokenParticipantIds = [];
      }
    }, options.fallback ?? 'Could not update review mode.');
  }

  private readonly toggleReviewMode = (): void => {
    const active = !normalizeReviewState(this.detail?.reviewState).active;
    void this.updateReview(
      {
        active,
        filter: 'All',
        filterParticipantId: null,
        speakerParticipantId: null,
        focusActive: false,
        focusEntryKey: null,
      },
      { clearSpoken: !active },
    );
  };

  private readonly changeReviewFilter = (filter: ReviewFilterType, participantId?: string | null): void => {
    void this.updateReview({
      active: true,
      filter,
      filterParticipantId: filter === 'Participant' ? participantId ?? null : null,
      speakerParticipantId: null,
      focusActive: false,
      focusEntryKey: null,
    });
  };

  private readonly resetReview = (): void => {
    void this.updateReview(
      {
        active: true,
        filter: 'All',
        filterParticipantId: null,
        speakerParticipantId: null,
        focusActive: false,
        focusEntryKey: null,
      },
      { clearSpoken: true },
    );
  };

  private readonly startFocus = (): void => {
    if (!this.detail) {
      return;
    }

    const context = this.currentFocusContext();
    const slide = context?.queue[0];
    if (!context || !slide || !context.reviewState.active) {
      return;
    }

    const owners = focusSlideOwners(this.detail, slide);
    void this.updateReview(
      this.reviewRequest(context.reviewState, owners[0]?.id ?? null, true, slide.key),
      { fallback: 'Could not start the focus walkthrough.' },
    );
  };

  private readonly exitFocus = (): void => {
    if (!this.detail) {
      return;
    }

    const state = normalizeReviewState(this.detail.reviewState);
    if (!state.active) {
      return;
    }

    if (this.editingGroupId) {
      this.cancelEditGroup();
    }

    void this.updateReview(this.reviewRequest(state, null, false, null), {
      fallback: 'Could not exit focus mode.',
    });
  };

  private async navigateFocus(direction: 'prev' | 'next'): Promise<void> {
    if (!this.detail || !this.token || this.detail.status !== 'Discussing') {
      return;
    }

    const context = this.currentFocusContext();
    if (!context || !context.reviewState.active || !context.reviewState.focusActive || context.queue.length === 0) {
      return;
    }

    const currentIndex = context.slide ? context.queue.indexOf(context.slide) : 0;
    const targetIndex = currentIndex + (direction === 'next' ? 1 : -1);
    if (targetIndex < 0 || targetIndex >= context.queue.length) {
      return;
    }

    const target = context.queue[targetIndex];
    if (this.editingGroupId) {
      this.cancelEditGroup();
    }
    const owners = focusSlideOwners(this.detail, target);
    await this.updateReview(
      this.reviewRequest(context.reviewState, owners[0]?.id ?? null, true, target.key),
      { fallback: 'Could not move the focus walkthrough.' },
    );
  }

  private async selectFocusOwner(participantId: string): Promise<void> {
    if (!this.detail) {
      return;
    }

    const context = this.currentFocusContext();
    if (!context?.slide || !context.reviewState.active || !context.reviewState.focusActive) {
      return;
    }

    const owners = focusSlideOwners(this.detail, context.slide);
    if (!owners.some((owner) => owner.id === participantId) || context.reviewState.speakerParticipantId === participantId) {
      return;
    }

    await this.updateReview(
      this.reviewRequest(context.reviewState, participantId, true, context.slide.key),
      { fallback: 'Could not select the speaker.' },
    );
  }

  private async jumpToFocusEntry(key: string): Promise<void> {
    if (!this.detail || !this.token || this.detail.status !== 'Discussing') {
      return;
    }

    const reviewState = normalizeReviewState(this.detail.reviewState);
    if (!reviewState.active) {
      return;
    }

    const queue = focusQueue({ ...this.detail, reviewState });
    const slide = queue.find((entry) => entry.key === key);
    if (!slide) {
      return;
    }

    if (this.editingGroupId) {
      this.cancelEditGroup();
    }
    const owners = focusSlideOwners(this.detail, slide);
    await this.updateReview(
      this.reviewRequest(reviewState, owners[0]?.id ?? null, true, slide.key),
      { fallback: 'Could not focus that entry.' },
    );
  }

  private async nextFocusOwner(): Promise<void> {
    if (!this.detail) {
      return;
    }

    const context = this.currentFocusContext();
    if (!context?.slide || !context.reviewState.active || !context.reviewState.focusActive) {
      return;
    }

    const owners = focusSlideOwners(this.detail, context.slide);
    if (owners.length <= 1) {
      return;
    }

    const currentIndex = owners.findIndex((owner) => owner.id === context.reviewState.speakerParticipantId);
    const nextOwner = owners[(currentIndex + 1) % owners.length];
    await this.updateReview(
      this.reviewRequest(context.reviewState, nextOwner.id, true, context.slide.key),
      { fallback: 'Could not advance the speaker.' },
    );
  }

  private readonly onDocumentKeyDown = (event: KeyboardEvent): void => {
    if (!this.detail || this.detail.status !== 'Discussing') {
      return;
    }

    const reviewState = normalizeReviewState(this.detail.reviewState);
    if (!reviewState.active || !reviewState.focusActive) {
      return;
    }

    if (event.target instanceof HTMLElement) {
      const tag = event.target.tagName;
      if (tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT' || event.target.isContentEditable) {
        return;
      }
    }

    if (event.key === 'Escape') {
      if (this.isFacilitatorSession()) {
        event.preventDefault();
        this.exitFocus();
      }
      return;
    }

    if (!this.isFacilitatorSession()) {
      return;
    }

    if (event.key === 'ArrowRight') {
      event.preventDefault();
      void this.navigateFocus('next');
    } else if (event.key === 'ArrowLeft') {
      event.preventDefault();
      void this.navigateFocus('prev');
    }
  };

  private async pickRandomSpeaker(): Promise<void> {
    if (!this.token || !this.detail || this.detail.status !== 'Discussing') {
      return;
    }

    const reviewState = normalizeReviewState(this.detail.reviewState);
    if (!reviewState.active) {
      return;
    }

    const candidates = reviewSpeakerCandidates(this.detail, reviewState);
    if (candidates.length === 0) {
      return;
    }

    const remaining = candidates.filter((participant) => !this.spokenParticipantIds.includes(participant.id));
    const resetPool = remaining.length === 0;
    const pool = resetPool ? candidates : remaining;
    const chosen = pool[Math.floor(Math.random() * pool.length)];
    const nextSpoken = resetPool ? [chosen.id] : [...this.spokenParticipantIds, chosen.id];

    await this.run(async () => {
      const updated = await updateReviewState(
        this.retrospectiveId,
        {
          active: true,
          filter: reviewState.filter,
          filterParticipantId:
            reviewState.filter === 'Participant' ? reviewState.filterParticipantId ?? null : null,
          speakerParticipantId: chosen.id,
          focusActive: reviewState.focusActive,
          focusEntryKey: reviewState.focusEntryKey ?? null,
        },
        this.token!,
      );
      if (this.detail) {
        this.detail = { ...this.detail, reviewState: normalizeReviewState(updated) };
      }
      this.spokenParticipantIds = nextSpoken;
    }, 'Could not pick a random speaker.');
  }

  private getColumnElement(columnId: string): HTMLElement | null {
    return this.host.querySelector<HTMLElement>(`.board-column[data-column-id="${columnId}"]`);
  }

  private getColumnGrip(columnId: string): HTMLElement | null {
    return this.host.querySelector<HTMLElement>(`[data-column-grip="${columnId}"]`);
  }

  private captureColumnRects(): Map<string, DOMRect> {
    const rects = new Map<string, DOMRect>();
    if (!this.detail) {
      return rects;
    }

    for (const column of orderedColumns(this.detail.columns)) {
      const element = this.getColumnElement(column.id);
      if (element) {
        rects.set(column.id, element.getBoundingClientRect());
      }
    }

    return rects;
  }

  private playFlip(previous: Map<string, DOMRect>): void {
    if (window.matchMedia?.('(prefers-reduced-motion: reduce)').matches) {
      return;
    }

    for (const [columnId, oldRect] of previous) {
      const element = this.getColumnElement(columnId);
      if (!element) {
        continue;
      }

      const now = element.getBoundingClientRect();
      const dx = oldRect.left - now.left;
      const dy = oldRect.top - now.top;
      if (Math.abs(dx) < 0.5 && Math.abs(dy) < 0.5) {
        continue;
      }

      element.animate(
        [
          { transform: `translate(${dx}px, ${dy}px)` },
          { transform: 'translate(0, 0)' },
        ],
        {
          duration: 340,
          easing: 'cubic-bezier(0.22, 1, 0.36, 1)',
        },
      );
    }
  }

  private cardFlipElements(): HTMLElement[] {
    return Array.from(
      this.host.querySelectorAll<HTMLElement>('.feedback-card[data-card-id], .group-row[data-group-id]'),
    );
  }

  private cardFlipKey(element: HTMLElement): string | null {
    if (element.dataset.cardId) {
      return `card-${element.dataset.cardId}`;
    }

    return element.dataset.groupId ? `group-${element.dataset.groupId}` : null;
  }

  private captureCardRects(): Map<string, DOMRect> {
    const rects = new Map<string, DOMRect>();
    for (const element of this.cardFlipElements()) {
      const key = this.cardFlipKey(element);
      if (key) {
        rects.set(key, element.getBoundingClientRect());
      }
    }

    return rects;
  }

  private playCardFlip(previous: Map<string, DOMRect>): void {
    if (window.matchMedia?.('(prefers-reduced-motion: reduce)').matches) {
      return;
    }

    for (const element of this.cardFlipElements()) {
      const key = this.cardFlipKey(element);
      const oldRect = key ? previous.get(key) : null;
      if (!oldRect) {
        continue;
      }

      const now = element.getBoundingClientRect();
      const dx = oldRect.left - now.left;
      const dy = oldRect.top - now.top;
      if (Math.abs(dx) < 0.5 && Math.abs(dy) < 0.5) {
        continue;
      }

      element.animate(
        [
          { transform: `translate(${dx}px, ${dy}px)` },
          { transform: 'translate(0, 0)' },
        ],
        {
          duration: 300,
          easing: 'cubic-bezier(0.22, 1, 0.36, 1)',
        },
      );
    }
  }

  private onColumnHeaderPointerDown(event: PointerEvent, columnId: string): void {
    if (event.button !== 0 || this.busy || !this.detail || !this.token) {
      return;
    }

    const target = event.target instanceof Element ? event.target : null;
    if (target?.closest('.column-menu-button, .board-column__menu, form, input, select, textarea')) {
      return;
    }

    event.preventDefault();
    this.openColumnMenuId = null;
    this.editingColumnId = null;
    this.getColumnGrip(columnId)?.focus({ preventScroll: true });
    this.removeColumnDragListeners();
    this.columnDrag = {
      columnId,
      pointerId: event.pointerId,
      initialOrder: orderedColumns(this.detail.columns).map((column) => column.id),
    };
    this.draggingColumnId = columnId;
    window.addEventListener('pointermove', this.onColumnPointerMove);
    window.addEventListener('pointerup', this.onColumnPointerUp);
    window.addEventListener('pointercancel', this.onColumnPointerUp);
  }

  private readonly onColumnPointerMove = (event: PointerEvent): void => {
    const drag = this.columnDrag;
    const detail = this.detail;
    if (!drag || !detail || event.pointerId !== drag.pointerId) {
      return;
    }

    const columns = orderedColumns(detail.columns);
    const fromIndex = columns.findIndex((column) => column.id === drag.columnId);
    if (fromIndex < 0) {
      return;
    }

    const centers = columns.map((column) => {
      const element = this.getColumnElement(column.id);
      if (!element) {
        return 0;
      }

      const rect = element.getBoundingClientRect();
      return rect.left + rect.width / 2;
    });

    let targetIndex = fromIndex;
    for (let index = 0; index < centers.length; index++) {
      if (index === fromIndex) {
        continue;
      }

      if (index < fromIndex && event.clientX < centers[index]) {
        targetIndex = index;
        break;
      }

      if (index > fromIndex && event.clientX > centers[index]) {
        targetIndex = index;
      }
    }

    if (targetIndex === fromIndex) {
      return;
    }

    const previous = this.captureColumnRects();
    const [moved] = columns.splice(fromIndex, 1);
    columns.splice(targetIndex, 0, moved);
    this.pendingFlip = previous;
    this.detail = {
      ...detail,
      columns: columns.map((column, index) => ({ ...column, position: index })),
    };
  };

  private readonly onColumnPointerUp = (event: PointerEvent): void => {
    const drag = this.columnDrag;
    if (!drag || event.pointerId !== drag.pointerId) {
      return;
    }

    this.removeColumnDragListeners();
    this.columnDrag = null;
    this.draggingColumnId = null;
    const currentOrder = this.detail ? orderedColumns(this.detail.columns).map((column) => column.id) : [];
    if (currentOrder.join('|') !== drag.initialOrder.join('|')) {
      void this.persistColumnOrder(currentOrder);
    }
  };

  private onColumnGripKeyDown(event: KeyboardEvent, columnId: string): void {
    if (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight') {
      return;
    }

    event.preventDefault();
    if (!this.detail || !this.token || this.busy) {
      return;
    }

    const columns = orderedColumns(this.detail.columns);
    const fromIndex = columns.findIndex((column) => column.id === columnId);
    if (fromIndex < 0) {
      return;
    }

    const offset = event.key === 'ArrowLeft' ? -1 : 1;
    const toIndex = Math.min(columns.length - 1, Math.max(0, fromIndex + offset));
    if (toIndex === fromIndex) {
      return;
    }

    const previous = this.captureColumnRects();
    const [moved] = columns.splice(fromIndex, 1);
    columns.splice(toIndex, 0, moved);
    this.pendingFlip = previous;
    this.pendingFocusColumnId = columnId;
    this.detail = {
      ...this.detail,
      columns: columns.map((column, index) => ({ ...column, position: index })),
    };
    void this.persistColumnOrder(columns.map((column) => column.id));
  }

  private removeColumnDragListeners(): void {
    window.removeEventListener('pointermove', this.onColumnPointerMove);
    window.removeEventListener('pointerup', this.onColumnPointerUp);
    window.removeEventListener('pointercancel', this.onColumnPointerUp);
  }

  private async persistColumnOrder(columnIds: string[]): Promise<void> {
    if (!this.token || columnIds.length === 0) {
      return;
    }

    await this.run(async () => {
      const ordered = await reorderColumns(this.retrospectiveId, columnIds, this.token!);
      if (this.detail) {
        this.detail = { ...this.detail, columns: orderedColumns(ordered) };
      }
    }, 'Could not save the tab order.');
  }

  private async changeGroup(item: FeedbackItem, groupId: string): Promise<void> {
    if (!this.token) {
      return;
    }

    const previousGroupId = item.groupId;
    const previousGroupSize = this.activeGroupSize(previousGroupId);
    await this.run(async () => {
      this.pendingCardFlip = this.captureCardRects();
      const updated = groupId
        ? await moveFeedback(item.id, { groupId }, this.token!)
        : await moveFeedback(item.id, { removeFromGroup: true }, this.token!);
      this.applyFeedbackUpsert(updated);
      if (previousGroupId && previousGroupId !== updated.groupId && previousGroupSize <= 2) {
        this.applyGroupDissolved(previousGroupId);
      }
    }, 'Could not move the card into the stack.');
  }

  private async groupWith(item: FeedbackItem, targetFeedbackId: string): Promise<void> {
    if (!this.token || item.id === targetFeedbackId) {
      return;
    }

    const previousGroupId = item.groupId;
    const previousGroupSize = this.activeGroupSize(previousGroupId);
    await this.run(async () => {
      const result = await groupFeedbackWith(item.id, targetFeedbackId, this.token!);
      if (!this.detail) {
        return;
      }

      this.pendingCardFlip = this.captureCardRects();
      const movedIds = new Set(result.movedFeedbackIds);
      const groups = this.detail.groups.some((group) => group.id === result.group.id)
        ? this.detail.groups.map((group) => (group.id === result.group.id ? result.group : group))
        : [...this.detail.groups, result.group];
      this.detail = {
        ...this.detail,
        groups,
        feedback: this.detail.feedback.map((feedback) =>
          movedIds.has(feedback.id)
            ? { ...feedback, groupId: result.group.id, columnId: result.group.columnId }
            : feedback,
        ),
      };
      if (previousGroupId && previousGroupId !== result.group.id && previousGroupSize <= 2) {
        this.applyGroupDissolved(previousGroupId);
      }
      this.openCardMenuId = null;
    }, 'Could not group the feedback.');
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

  private async saveDraftFromComposer(): Promise<void> {
    const content = this.newFeedbackContent.trim();
    const columnId = this.detail ? this.selectedColumnId(this.detail) : '';
    if (!content || !columnId || !this.token) {
      return;
    }

    await this.run(async () => {
      const created = await createDraft(
        this.retrospectiveId,
        { content, columnId, isAnonymous: this.newFeedbackAnonymous, isPrivate: this.newFeedbackPrivate },
        this.token!,
      );
      this.drafts = [created, ...this.drafts.filter((draft) => draft.id !== created.id)];
      this.newFeedbackContent = '';
      this.newFeedbackAnonymous = false;
      this.newFeedbackPrivate = false;
    }, 'Could not save the draft.');
  }

  private startEditDraft(draft: FeedbackDraft): void {
    const columns = this.detail ? orderedColumns(this.detail.columns) : [];
    this.editingDraftId = draft.id;
    this.editDraftContent = draft.content;
    this.editDraftColumnId = columns.some((column) => column.id === draft.columnId)
      ? draft.columnId
      : columns[0]?.id ?? draft.columnId;
    this.editDraftAnonymous = draft.isAnonymous;
    this.editDraftPrivate = draft.isPrivate;
    this.openColumnMenuId = null;
    this.actionError = null;
  }

  private cancelEditDraft(): void {
    this.editingDraftId = null;
    this.editDraftContent = '';
    this.editDraftColumnId = '';
    this.editDraftAnonymous = false;
    this.editDraftPrivate = false;
  }

  private async saveDraftEdit(draft: FeedbackDraft): Promise<void> {
    const content = this.editDraftContent.trim();
    if (!content || !this.editDraftColumnId || !this.token) {
      return;
    }

    await this.run(async () => {
      const updated = await updateDraft(
        draft.id,
        {
          content,
          columnId: this.editDraftColumnId,
          isAnonymous: this.editDraftAnonymous,
          isPrivate: this.editDraftPrivate,
        },
        this.token!,
      );
      this.drafts = this.drafts.map((entry) => (entry.id === updated.id ? updated : entry));
      this.cancelEditDraft();
    }, 'Could not update the draft.');
  }

  private async saveAndPublishDraftEdit(draft: FeedbackDraft): Promise<void> {
    const content = this.editDraftContent.trim();
    if (!content || !this.editDraftColumnId || !this.token) {
      return;
    }

    await this.run(async () => {
      const updated = await updateDraft(
        draft.id,
        {
          content,
          columnId: this.editDraftColumnId,
          isAnonymous: this.editDraftAnonymous,
          isPrivate: this.editDraftPrivate,
        },
        this.token!,
      );
      this.drafts = this.drafts.map((entry) => (entry.id === updated.id ? updated : entry));
      const published = await publishDraft(updated.id, this.token!);
      this.drafts = this.drafts.filter((entry) => entry.id !== draft.id);
      this.ownFeedbackIds.add(published.id);
      this.applyFeedbackUpsert(published);
      this.cancelEditDraft();
    }, 'Could not post the draft changes.');
  }

  private async removeDraft(draft: FeedbackDraft): Promise<void> {
    if (!this.token) {
      return;
    }

    await this.run(async () => {
      await deleteDraft(draft.id, this.token!);
      this.drafts = this.drafts.filter((entry) => entry.id !== draft.id);
      if (this.editingDraftId === draft.id) {
        this.cancelEditDraft();
      }
    }, 'Could not delete the draft.');
  }

  private async publishDraftItem(draft: FeedbackDraft): Promise<void> {
    if (!this.token) {
      return;
    }

    await this.run(async () => {
      const published = await publishDraft(draft.id, this.token!);
      this.drafts = this.drafts.filter((entry) => entry.id !== draft.id);
      this.ownFeedbackIds.add(published.id);
      this.applyFeedbackUpsert(published);
    }, 'Could not post the draft.');
  }

  private async publishAllDraftItems(): Promise<void> {
    if (!this.token || this.drafts.length === 0) {
      return;
    }

    const count = this.drafts.length;
    if (
      !(await confirmAction({
        message: `Post all ${count} drafts to the board? They will become visible to everyone.`,
        confirmLabel: 'Post all drafts',
      }))
    ) {
      return;
    }

    await this.run(async () => {
      const published = await publishAllDrafts(this.retrospectiveId, this.token!);
      this.drafts = [];
      this.cancelEditDraft();
      for (const item of published) {
        this.ownFeedbackIds.add(item.id);
        this.applyFeedbackUpsert(item);
      }
    }, 'Could not post all drafts.');
  }

  private async removeFromStack(item: FeedbackItem): Promise<void> {
    if (!this.token || !item.groupId) {
      return;
    }

    const previousGroupId = item.groupId;
    const previousGroupSize = this.activeGroupSize(previousGroupId);
    await this.run(async () => {
      this.pendingCardFlip = this.captureCardRects();
      const updated = await moveFeedback(item.id, { removeFromGroup: true }, this.token!);
      this.applyFeedbackUpsert(updated);
      if (previousGroupId && previousGroupSize <= 2) {
        this.applyGroupDissolved(previousGroupId);
      }
      this.openCardMenuId = null;
    }, 'Could not remove the card from the stack.');
  }

  private startEditGroup(group: FeedbackGroup): void {
    this.editingGroupId = group.id;
    this.editGroupTitle = group.title ?? '';
    this.openStackMenuId = null;
    this.pendingFocusGroupId = group.id;
  }

  private cancelEditGroup(): void {
    this.editingGroupId = null;
    this.editGroupTitle = '';
  }

  private async saveGroup(group: FeedbackGroup): Promise<void> {
    if (!this.token) {
      return;
    }

    const title = this.editGroupTitle.trim();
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
    }, 'Could not rename the stack.');
  }

  private async removeGroup(group: FeedbackGroup): Promise<void> {
    if (
      !this.token ||
      !(await confirmAction({
        message: group.title
          ? `Dissolve the stack "${group.title}"? Its cards will return to the board individually.`
          : 'Dissolve this stack? Its cards will return to the board individually.',
        confirmLabel: 'Dissolve stack',
        danger: true,
      }))
    ) {
      return;
    }

    await this.run(async () => {
      await deleteGroup(group.id, this.token!);
      if (this.detail) {
        this.pendingCardFlip = this.captureCardRects();
        this.detail = {
          ...this.detail,
          groups: this.detail.groups.filter((entry) => entry.id !== group.id),
          feedback: this.detail.feedback.map((item) =>
            item.groupId === group.id ? { ...item, groupId: null } : item,
          ),
        };
      }
      this.expandedGroupIds = this.expandedGroupIds.filter((id) => id !== group.id);
      this.openStackMenuId = null;
    }, 'Could not dissolve the stack.');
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
    if (
      !this.token ||
      !(await confirmAction({
        message: 'Delete this action item?',
        confirmLabel: 'Delete',
        danger: true,
      }))
    ) {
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

  private async transition(kind: 'start' | 'ice-breaker' | 'discuss' | 'complete'): Promise<void> {
    if (!this.token) {
      return;
    }

    if (
      kind === 'complete' &&
      !(await confirmAction({
        message: 'Complete the retrospective? The board becomes read-only.',
        confirmLabel: 'Complete session',
        danger: true,
      }))
    ) {
      return;
    }

    await this.run(async () => {
      if (kind === 'start') {
        await startRetrospective(this.retrospectiveId, this.token!);
      } else if (kind === 'ice-breaker') {
        await startIceBreaker(this.retrospectiveId, this.token!);
      } else if (kind === 'discuss') {
        await discussRetrospective(this.retrospectiveId, this.token!);
      } else {
        await completeRetrospective(this.retrospectiveId, this.token!);
      }
      await this.reloadDetail();
    }, 'Could not change the session stage.');
  }

  private async advanceIceBreaker(kind: 'next-topic' | 'next-speaker'): Promise<void> {
    if (!this.token) {
      return;
    }

    await this.run(async () => {
      const state =
        kind === 'next-topic'
          ? await nextIceBreakerTopic(this.retrospectiveId, this.token!)
          : await nextIceBreakerSpeaker(this.retrospectiveId, this.token!);
      if (this.detail) {
        this.detail = { ...this.detail, iceBreaker: normalizeIceBreakerState(state) };
      }
    }, 'Could not update the ice breaker.');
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
    if (
      !this.token ||
      !(await confirmAction({
        message: 'Revoke the current invitation link?',
        confirmLabel: 'Revoke',
        danger: true,
      }))
    ) {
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

    if (detail.status === 'IceBreaker') {
      return (
        <div class="page board-page ice-breaker-page">
          <div class="board-topline no-print">
            <button class="btn btn--nav" type="button" onClick={() => navigate(`/teams/${detail.teamId}`)}>
              ← {detail.teamName}
            </button>
            <div class="board-topline__actions">{renderRealtimeStatus(this.realtimeStatus)}</div>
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
            })}
          </div>

          {renderIceBreaker({
            detail,
            isFacilitator,
            currentParticipantId,
            busy: this.busy,
            onNextTopic: () => {
              void this.advanceIceBreaker('next-topic');
            },
            onNextSpeaker: () => {
              void this.advanceIceBreaker('next-speaker');
            },
            onStartDiscussion: () => {
              void this.transition('discuss');
            },
            onSkip: () => {
              void this.transition('discuss');
            },
          })}
        </div>
      );
    }

    const columns = orderedColumns(detail.columns ?? []);
    const selectedColumnId = this.selectedColumnId(detail);
    const isCompleted = detail.status === 'Completed';
    const reviewState = detail.status === 'Discussing' ? normalizeReviewState(detail.reviewState) : inactiveReviewState();
    const reviewFiltering = reviewState.active && reviewState.filter !== 'All';
    const reviewDetail = applyReviewFilter({ ...detail, reviewState });
    const visibleReviewFeedback = reviewState.active
      ? reviewVisibleFeedback(detail, reviewState)
      : detail.feedback;
    const reviewFilterChoices = reviewFilterParticipants(detail, reviewState.filterParticipantId);
    const reviewAnonymousCards = reviewAnonymousCount(detail);
    const speakerCandidates = reviewState.active ? reviewSpeakerCandidates(detail, reviewState) : [];
    const reviewFocusQueue = focusQueue({ ...detail, reviewState });
    const focusActive = reviewState.active && reviewState.focusActive;
    const focusIndexRaw = reviewFocusQueue.findIndex((entry) => entry.key === reviewState.focusEntryKey);
    const focusIndex = focusIndexRaw >= 0 ? focusIndexRaw : 0;
    const focusSlide = focusActive ? reviewFocusQueue[focusIndex] ?? null : null;
    const focusGroupEditing =
      focusSlide?.type === 'stack' ? this.editingGroupId === focusSlide.group.id : false;
    const focusOwners = focusSlide ? focusSlideOwners(detail, focusSlide) : [];
    const focusHasAnonymous = focusSlide ? focusSlideHasAnonymous(focusSlide) : false;
    const canReorderColumns = !isCompleted && (hasParticipant || isFacilitator);
    const canManageColumns = isFacilitator && detail.workspacePlan === 'Pro' && !isCompleted;
    const canDragCards = hasParticipant && detail.status === 'Discussing' && !this.busy;
    const showDraftsPanel =
      hasParticipant &&
      (this.drafts.length > 0 || detail.status === 'Collecting' || detail.status === 'Discussing' || isCompleted);
    const canEditDrafts = detail.status === 'Collecting' || detail.status === 'Discussing';
    const canPublishDrafts = canEditDrafts && !detail.isFeedbackLocked;
    const viewSummary = () => navigate(`/retrospectives/${this.retrospectiveId}/summary`);
    const renderCard = (item: FeedbackItem, inStack: boolean) =>
      renderFeedbackCard({
        item,
        detail,
        hasParticipant,
        isFacilitator,
        busy: this.busy,
        columns,
        editing: this.editingFeedbackId === item.id,
        editContent: this.editContent,
        editAnonymous: this.editAnonymous,
        votesRemaining,
        canDrag: canDragCards,
        inStack,
        speaking: reviewItemIsSpeaking(item, reviewState),
        canFocus: isFacilitator && reviewState.active,
        menuOpen: this.openCardMenuId === item.id,
        onCardPointerDown: (target, event) => {
          this.onCardPointerDown(target, event);
        },
        onToggleMenu: (target, event) => {
          this.toggleCardMenu(target, event);
        },
        onRemoveFromStack: (target) => {
          void this.removeFromStack(target);
        },
        onFocus: (target) => {
          void this.jumpToFocusEntry(target.groupId ? `group:${target.groupId}` : `card:${target.id}`);
        },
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
        onTogglePrivate: (target) => {
          void this.toggleFeedbackPrivacy(target);
        },
        onChangeColumn: (target, nextColumnId) => {
          void this.changeColumn(target, nextColumnId);
        },
        onGroupWith: (target, targetFeedbackId) => {
          void this.groupWith(target, targetFeedbackId);
        },
        onToggleReaction: (target, reactionType) => {
          void this.toggleReaction(target, reactionType);
        },
        onToggleVote: (target) => {
          void this.toggleVote(target);
        },
      });

    return (
      <div class="page board-page">
        <div class="board-topline no-print">
          <button class="btn btn--nav" type="button" onClick={() => navigate(`/teams/${detail.teamId}`)}>
            ← {detail.teamName}
          </button>
          <div class="board-topline__actions">
            {renderRealtimeStatus(this.realtimeStatus)}
            {isFacilitator && !isCompleted
              ? renderBoardSettings({
                  open: this.settingsOpen,
                  busy: this.busy,
                  votesDraft: this.votesDraft,
                  error: this.settingsError,
                  onToggle: (event) => this.toggleSettings(event),
                  onVotesDraftChange: (value) => this.onVotesDraftChange(value),
                  onSaveVotes: (event) => {
                    void this.saveVotes(event);
                  },
                })
              : null}
          </div>
        </div>

        {renderBoardHeader({ detail, hasParticipant, currentParticipantId, votesRemaining })}

        {this.actionError ? (
          <p class="error-banner no-print" role="alert">
            {this.actionError}
          </p>
        ) : null}

        {!isCompleted ? (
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
            })}
          </div>
        ) : null}

        <div class="no-print">
          {renderFeedbackComposer({
            detail,
            hasParticipant,
            busy: this.busy,
            columns,
            columnId: selectedColumnId,
            content: this.newFeedbackContent,
            anonymous: this.newFeedbackAnonymous,
            isPrivate: this.newFeedbackPrivate,
            onColumnChange: (columnId) => {
              this.newFeedbackColumnId = columnId;
            },
            onContentChange: (value) => {
              this.newFeedbackContent = value;
            },
            onAnonymousChange: (checked) => {
              this.newFeedbackAnonymous = checked;
            },
            onPrivateChange: (checked) => {
              this.newFeedbackPrivate = checked;
            },
            onSubmit: (event) => {
              void this.submitFeedback(event);
            },
            onSaveDraft: () => {
              void this.saveDraftFromComposer();
            },
            onViewSummary: viewSummary,
          })}
        </div>

        {showDraftsPanel ? (
          <div class="no-print">
            {renderDraftsPanel({
              detail,
              drafts: this.drafts,
              columns,
              canEdit: canEditDrafts,
              canPublish: canPublishDrafts,
              busy: this.busy,
              editingDraftId: this.editingDraftId,
              editContent: this.editDraftContent,
              editColumnId: this.editDraftColumnId,
              editAnonymous: this.editDraftAnonymous,
              editPrivate: this.editDraftPrivate,
              onStartEdit: (draft) => this.startEditDraft(draft),
              onCancelEdit: () => this.cancelEditDraft(),
              onEditContentChange: (value) => (this.editDraftContent = value),
              onEditColumnChange: (columnId) => (this.editDraftColumnId = columnId),
              onEditAnonymousChange: (checked) => (this.editDraftAnonymous = checked),
              onEditPrivateChange: (checked) => (this.editDraftPrivate = checked),
              onSave: (draft) => {
                void this.saveDraftEdit(draft);
              },
              onSaveAndPublish: (draft) => {
                void this.saveAndPublishDraftEdit(draft);
              },
              onDelete: (draft) => {
                void this.removeDraft(draft);
              },
              onPublish: (draft) => {
                void this.publishDraftItem(draft);
              },
              onPublishAll: () => {
                void this.publishAllDraftItems();
              },
            })}
          </div>
        ) : null}

        {!isCompleted ? (
          <div class="board-tabs-bar no-print">
            <div class="board-tabs-bar__copy">
              <span class="eyebrow">Board tabs</span>
              <span class="muted">
                {isFacilitator && !canManageColumns
                  ? 'Custom tabs are available on the Pro plan.'
                  : 'Drag a tab by its grip, or focus it and use ← / →, to reorder.'}
              </span>
            </div>
            {isFacilitator ? (
              this.addingColumn ? (
                <form
                  class="add-column-form"
                  onSubmit={(event) => {
                    void this.submitColumn(event);
                  }}
                >
                  <label class="visually-hidden" htmlFor="new-column-title">
                    New tab title
                  </label>
                  <input
                    class="input"
                    id="new-column-title"
                    type="text"
                    maxLength={60}
                    placeholder="New tab title"
                    value={this.newColumnTitle}
                    onInput={(event) => (this.newColumnTitle = (event.target as HTMLInputElement).value)}
                  />
                  <button class="btn btn--primary btn--small" type="submit" disabled={this.busy || !this.newColumnTitle.trim()}>
                    Add tab
                  </button>
                  <button class="btn btn--small" type="button" disabled={this.busy} onClick={() => this.cancelAddColumn()}>
                    Cancel
                  </button>
                </form>
              ) : (
                <button
                  class="btn btn--small"
                  type="button"
                  disabled={this.busy || !canManageColumns}
                  title={!canManageColumns ? 'Custom tabs are available on the Pro plan.' : undefined}
                  onClick={() => this.startAddColumn()}
                >
                  <span aria-hidden="true">＋</span> Add tab
                  {detail.workspacePlan !== 'Pro' ? <span class="pro-tag">Pro</span> : null}
                </button>
              )
            ) : null}
          </div>
        ) : null}

        {detail.status === 'Discussing'
          ? renderReviewBar({
              detail,
              isFacilitator,
              busy: this.busy,
              reviewState,
              filterParticipants: reviewFilterChoices,
              speakerCandidates,
              anonymousCount: reviewAnonymousCards,
              visibleFeedback: visibleReviewFeedback,
              spokenParticipantIds: this.spokenParticipantIds,
              focusAvailable: reviewFocusQueue.length > 0,
              onToggle: () => this.toggleReviewMode(),
              onStartFocus: () => this.startFocus(),
              onFilterChange: (filter, participantId) => this.changeReviewFilter(filter, participantId),
              onPickSpeaker: () => {
                void this.pickRandomSpeaker();
              },
              onReset: () => this.resetReview(),
            })
          : null}

        <div class="board-columns">
          {columns.map((column) => {
            const accent = columnAccent(column.title);
            const entries = columnBoardEntries(reviewDetail, column.id);
            const itemCount = entries.reduce(
              (total, entry) => total + (entry.type === 'stack' ? entry.items.length : 1),
              0,
            );
            const totalColumnCount = detail.feedback.filter((item) => item.columnId === column.id).length;
            const isEditingColumn = this.editingColumnId === column.id;
            const isMenuOpen = this.openColumnMenuId === column.id;
            return (
              <section
                class={{
                  'board-column': true,
                  [`board-column--${accent}`]: true,
                  'board-column--dragging': this.draggingColumnId === column.id,
                }}
                data-column-id={column.id}
                aria-label={column.title}
                key={column.id}
              >
                <header
                  class="board-column__header"
                  onPointerDown={
                    canReorderColumns
                      ? (event) => this.onColumnHeaderPointerDown(event, column.id)
                      : undefined
                  }
                >
                  {isEditingColumn ? (
                    <form
                      class="column-title-form"
                      onSubmit={(event) => {
                        void this.submitColumnRename(event, column);
                      }}
                    >
                      <label class="visually-hidden" htmlFor={`column-title-${column.id}`}>
                        Tab title
                      </label>
                      <input
                        class="input"
                        id={`column-title-${column.id}`}
                        type="text"
                        maxLength={60}
                        value={this.editColumnTitle}
                        onInput={(event) => (this.editColumnTitle = (event.target as HTMLInputElement).value)}
                      />
                      <button class="btn btn--primary btn--small" type="submit" disabled={this.busy || !this.editColumnTitle.trim()}>
                        Save
                      </button>
                      <button class="btn btn--small" type="button" disabled={this.busy} onClick={() => this.cancelEditColumn()}>
                        Cancel
                      </button>
                    </form>
                  ) : (
                    <h2>{column.title}</h2>
                  )}
                  <div class="board-column__tools">
                    <span
                      class={{ 'board-column__count': true, 'board-column__count--filtered': reviewFiltering }}
                      title={reviewFiltering ? `Showing ${itemCount} of ${totalColumnCount} cards` : undefined}
                    >
                      {reviewFiltering ? `${itemCount}/${totalColumnCount}` : itemCount}
                    </span>
                    {canReorderColumns ? (
                      <button
                        class="column-grip"
                        type="button"
                        data-column-grip={column.id}
                        aria-label={`Reorder ${column.title} tab. Use left and right arrow keys.`}
                        title="Drag or use arrow keys to reorder"
                        disabled={this.busy}
                        onKeyDown={(event) => this.onColumnGripKeyDown(event, column.id)}
                      >
                        ⋮⋮
                      </button>
                    ) : null}
                    {canManageColumns ? (
                      <button
                        class="column-menu-button"
                        type="button"
                        aria-label={`${column.title} tab actions`}
                        aria-expanded={isMenuOpen}
                        aria-haspopup="menu"
                        disabled={this.busy}
                        onClick={(event) => this.toggleColumnMenu(column.id, event)}
                      >
                        ···
                      </button>
                    ) : null}
                    {isMenuOpen ? (
                      <div class="board-column__menu" role="menu">
                        <button
                          class="column-menu__item"
                          type="button"
                          role="menuitem"
                          onClick={() => this.startEditColumn(column)}
                        >
                          Rename
                        </button>
                        <button
                          class="column-menu__item column-menu__item--danger"
                          type="button"
                          role="menuitem"
                          onClick={() => {
                            void this.removeColumn(column);
                          }}
                        >
                          Delete
                        </button>
                      </div>
                    ) : null}
                  </div>
                </header>
                <div class="board-column__cards">
                  {entries.length === 0 ? (
                    <p class="board-column__empty">
                      {detail.status === 'Draft'
                        ? 'Waiting for the session to start.'
                        : reviewFiltering
                          ? 'No cards match this filter.'
                          : 'Nothing here yet.'}
                    </p>
                  ) : (
                    entries.map((entry) =>
                      entry.type === 'stack'
                        ? renderFeedbackStack({
                            group: entry.group,
                            items: entry.items,
                            expanded: this.expandedGroupIds.includes(entry.group.id),
                            busy: this.busy,
                            canManage: hasParticipant && detail.status === 'Discussing' && !this.busy,
                            canFocus: isFacilitator && reviewState.active,
                            speaking: entry.items.some((item) => reviewItemIsSpeaking(item, reviewState)),
                            menuOpen: this.openStackMenuId === entry.group.id,
                            editingTitle: this.editingGroupId === entry.group.id,
                            editTitle: this.editGroupTitle,
                            onToggleExpand: (group) => {
                              this.toggleGroupExpanded(group.id);
                            },
                            onFocus: (group) => {
                              void this.jumpToFocusEntry(`group:${group.id}`);
                            },
                            onToggleMenu: (group, event) => {
                              this.toggleStackMenu(group.id, event);
                            },
                            onStartRename: (group) => {
                              this.startEditGroup(group);
                            },
                            onCancelRename: () => {
                              this.cancelEditGroup();
                            },
                            onEditTitleChange: (value) => {
                              this.editGroupTitle = value;
                            },
                            onSaveRename: (group, event) => {
                              event.preventDefault();
                              void this.saveGroup(group);
                            },
                            onDissolve: (group) => {
                              void this.removeGroup(group);
                            },
                            renderCard: (item) => renderCard(item, true),
                          })
                        : renderCard(entry.item, false),
                    )
                  )}
                </div>
              </section>
            );
          })}
        </div>

        <div class="board-sides">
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

        {focusActive
          ? renderFocusStage({
              isFacilitator,
              busy: this.busy,
              canReact: hasParticipant && detail.status === 'Discussing',
              canEditGroupTitle: isFacilitator && detail.status === 'Discussing',
              editingGroupTitle: focusGroupEditing,
              editGroupTitle: this.editGroupTitle,
              slide: focusSlide,
              index: focusIndex,
              total: reviewFocusQueue.length,
              owners: focusOwners,
              hasAnonymous: focusHasAnonymous,
              speakerParticipantId: reviewState.speakerParticipantId,
              onToggleReaction: (item, reactionType) => {
                void this.toggleReaction(item, reactionType);
              },
              onStartGroupTitleEdit: (group) => this.startEditGroup(group),
              onCancelGroupTitleEdit: () => this.cancelEditGroup(),
              onGroupTitleChange: (value) => {
                this.editGroupTitle = value;
              },
              onSaveGroupTitle: (group, event) => {
                event.preventDefault();
                void this.saveGroup(group);
              },
              onExit: () => this.exitFocus(),
              onPrev: () => {
                void this.navigateFocus('prev');
              },
              onNext: () => {
                void this.navigateFocus('next');
              },
              onNextOwner: () => {
                void this.nextFocusOwner();
              },
              onSelectOwner: (participantId) => {
                void this.selectFocusOwner(participantId);
              },
            })
          : null}
      </div>
    );
  }
}
