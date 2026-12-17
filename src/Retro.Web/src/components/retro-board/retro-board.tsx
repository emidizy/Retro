import { Component, Element as HostElement, Prop, State, h } from '@stencil/core';
import type { HubConnection } from '@microsoft/signalr';
import type { ActionItem, ActionItemStatus } from '../../models/action-items';
import type { ReactionType } from '../../models/engagement';
import type { FeedbackDraft } from '../../models/drafts';
import type { FeedbackGroup, FeedbackItem } from '../../models/feedback';
import type { RetrospectiveColumn, RetrospectiveDetail, RetroSession } from '../../models/retrospectives';
import { ApiError } from '../../services/api';
import { createAction, deleteAction, updateAction } from '../../services/action-items';
import { confirmAction } from '../../services/confirm';
import { createColumn, deleteColumn, reorderColumns, updateColumn } from '../../services/columns';
import { createDraft, deleteDraft, listDrafts, publishAllDrafts, publishDraft, updateDraft } from '../../services/drafts';
import { addReaction, addVote, removeReaction, removeVote } from '../../services/engagement';
import {
  createFeedback,
  createGroup,
  deleteFeedback,
  deleteGroup,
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
  revokeInvitation,
  startRetrospective,
} from '../../services/retrospectives';
import { connectRetroRealtime } from '../../services/realtime';
import { getRetroSession, getSession, setRetroSession } from '../../services/session';
import { navigate } from '../../services/router';
import { columnAccent, describeError } from '../../utils/format';
import {
  applyFeedbackUpsert as upsertFeedback,
  applyRealtimeEvent,
  feedbackForColumn,
  orderedColumns,
  remainingVotes,
  upsertActionItem,
} from './retro-board-state';
import { renderActionsPanel } from './parts/actions-panel';
import { renderBoardControls } from './parts/board-controls';
import { renderBoardHeader } from './parts/board-header';
import { renderDraftsPanel } from './parts/drafts-panel';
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

  private pendingFlip: Map<string, DOMRect> | null = null;

  private pendingFocusColumnId: string | null = null;

  async connectedCallback() {
    await this.initialize();
  }

  componentDidLoad() {
    window.addEventListener('pointerdown', this.onDocumentPointerDown);
  }

  componentDidRender() {
    if (this.pendingFlip) {
      const previous = this.pendingFlip;
      this.pendingFlip = null;
      this.playFlip(previous);
    }

    if (this.pendingFocusColumnId) {
      const columnId = this.pendingFocusColumnId;
      this.pendingFocusColumnId = null;
      this.getColumnGrip(columnId)?.focus({ preventScroll: true });
    }
  }

  disconnectedCallback() {
    this.destroyed = true;
    this.removeColumnDragListeners();
    window.removeEventListener('pointerdown', this.onDocumentPointerDown);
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

  private async changeColumn(item: FeedbackItem, columnId: string): Promise<void> {
    if (!this.token || columnId === item.columnId) {
      return;
    }

    await this.run(async () => {
      const updated = await moveFeedback(item.id, { columnId }, this.token!);
      this.applyFeedbackUpsert(updated);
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
    this.editingColumnId = null;
  }

  private readonly onDocumentPointerDown = (event: PointerEvent): void => {
    if (!this.openColumnMenuId) {
      return;
    }

    if (!(event.target instanceof Element)) {
      return;
    }

    if (event.target.closest('.board-column__menu') || event.target.closest('.column-menu-button')) {
      return;
    }

    this.openColumnMenuId = null;
  };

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
    if (
      !this.token ||
      !(await confirmAction({
        message: `Delete the group "${group.title}"? Its feedback will stay on the board.`,
        confirmLabel: 'Delete',
        danger: true,
      }))
    ) {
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

  private async transition(kind: 'start' | 'discuss' | 'complete'): Promise<void> {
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
    const columns = orderedColumns(detail.columns ?? []);
    const selectedColumnId = this.selectedColumnId(detail);
    const isCompleted = detail.status === 'Completed';
    const canReorderColumns = !isCompleted && (hasParticipant || isFacilitator);
    const canManageColumns = isFacilitator && detail.workspacePlan === 'Pro' && !isCompleted;
    const showDraftsPanel =
      hasParticipant &&
      (this.drafts.length > 0 || detail.status === 'Collecting' || detail.status === 'Discussing' || isCompleted);
    const canEditDrafts = detail.status === 'Collecting' || detail.status === 'Discussing';
    const canPublishDrafts = canEditDrafts && !detail.isFeedbackLocked;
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

        <div class="board-columns">
          {columns.map((column) => {
            const accent = columnAccent(column.title);
            const items = feedbackForColumn(detail, column.id);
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
                    <span class="board-column__count">{items.length}</span>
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
                        columns,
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
                        onTogglePrivate: (target) => {
                          void this.toggleFeedbackPrivacy(target);
                        },
                        onChangeColumn: (target, nextColumnId) => {
                          void this.changeColumn(target, nextColumnId);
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
