import { h } from '@stencil/core';
import type { ActionItem, ActionItemStatus } from '../../../models/action-items';
import type { RetrospectiveDetail } from '../../../models/retrospectives';
import { actionStatusLabel, formatDate } from '../../../utils/format';

export interface ActionsPanelProps {
  detail: RetrospectiveDetail;
  isFacilitator: boolean;
  busy: boolean;
  newDescription: string;
  newAssignee: string;
  newDueDate: string;
  newFeedbackId: string;
  editingActionId: string | null;
  editDescription: string;
  editAssignee: string;
  editDueDate: string;
  editStatus: ActionItemStatus;
  onNewDescriptionChange: (value: string) => void;
  onNewAssigneeChange: (value: string) => void;
  onNewDueDateChange: (value: string) => void;
  onNewFeedbackIdChange: (value: string) => void;
  onStartEdit: (action: ActionItem) => void;
  onCancelEdit: () => void;
  onEditDescriptionChange: (value: string) => void;
  onEditAssigneeChange: (value: string) => void;
  onEditDueDateChange: (value: string) => void;
  onEditStatusChange: (value: ActionItemStatus) => void;
  onSubmit: (event: Event) => void;
  onSave: (action: ActionItem) => void;
  onDelete: (action: ActionItem) => void;
}

export function renderActionsPanel({
  detail,
  isFacilitator,
  busy,
  newDescription,
  newAssignee,
  newDueDate,
  newFeedbackId,
  editingActionId,
  editDescription,
  editAssignee,
  editDueDate,
  editStatus,
  onNewDescriptionChange,
  onNewAssigneeChange,
  onNewDueDateChange,
  onNewFeedbackIdChange,
  onStartEdit,
  onCancelEdit,
  onEditDescriptionChange,
  onEditAssigneeChange,
  onEditDueDateChange,
  onEditStatusChange,
  onSubmit,
  onSave,
  onDelete,
}: ActionsPanelProps) {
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
              editingActionId === action.id ? (
                <li class="action-row action-row--editing" key={action.id}>
                  <div class="action-edit">
                    <div class="field">
                      <label class="field__label" htmlFor={`action-desc-${action.id}`}>
                        Description
                      </label>
                      <textarea
                        class="textarea"
                        id={`action-desc-${action.id}`}
                        rows={3}
                        maxLength={1000}
                        value={editDescription}
                        onInput={(event) => onEditDescriptionChange((event.target as HTMLTextAreaElement).value)}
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
                          onChange={(event) => onEditAssigneeChange((event.target as HTMLSelectElement).value)}
                        >
                          <option value="" selected={!editAssignee}>
                            Unassigned
                          </option>
                          {detail.participants.map((participant) => (
                            <option value={participant.id} selected={editAssignee === participant.id}>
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
                          value={editDueDate}
                          onInput={(event) => onEditDueDateChange((event.target as HTMLInputElement).value)}
                        />
                      </div>
                      <div class="field">
                        <label class="field__label" htmlFor={`action-status-${action.id}`}>
                          Status
                        </label>
                        <select
                          class="select"
                          id={`action-status-${action.id}`}
                          onChange={(event) => onEditStatusChange((event.target as HTMLSelectElement).value as ActionItemStatus)}
                        >
                          <option value="Open" selected={editStatus === 'Open'}>
                            Open
                          </option>
                          <option value="InProgress" selected={editStatus === 'InProgress'}>
                            In progress
                          </option>
                          <option value="Completed" selected={editStatus === 'Completed'}>
                            Completed
                          </option>
                        </select>
                      </div>
                    </div>
                    <div class="action-row__buttons">
                      <button
                        class="icon-btn icon-btn--primary icon-btn--wide"
                        type="button"
                        title="Save action item"
                        aria-label="Save action item"
                        disabled={busy}
                        onClick={() => onSave(action)}
                      >
                        <svg class="icon-btn__icon" viewBox="0 0 24 24" aria-hidden="true">
                          <path d="M20 6 9 17l-5-5" />
                        </svg>
                      </button>
                      <button
                        class="icon-btn icon-btn--wide"
                        type="button"
                        title="Cancel editing"
                        aria-label="Cancel editing"
                        onClick={onCancelEdit}
                      >
                        <svg class="icon-btn__icon" viewBox="0 0 24 24" aria-hidden="true">
                          <path d="M18 6 6 18" />
                          <path d="m6 6 12 12" />
                        </svg>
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
                      <button
                        class="icon-btn"
                        type="button"
                        title="Edit action item"
                        aria-label="Edit action item"
                        onClick={() => onStartEdit(action)}
                      >
                        <svg class="icon-btn__icon" viewBox="0 0 24 24" aria-hidden="true">
                          <path d="M12 20h9" />
                          <path d="M16.5 3.5a2.12 2.12 0 0 1 3 3L7 19l-4 1 1-4Z" />
                        </svg>
                      </button>
                      <button
                        class="icon-btn icon-btn--danger"
                        type="button"
                        title="Delete action item"
                        aria-label="Delete action item"
                        disabled={busy}
                        onClick={() => onDelete(action)}
                      >
                        <svg class="icon-btn__icon" viewBox="0 0 24 24" aria-hidden="true">
                          <path d="M3 6h18" />
                          <path d="M8 6V4h8v2" />
                          <path d="M19 6l-1 14H6L5 6" />
                          <path d="M10 11v6" />
                          <path d="M14 11v6" />
                        </svg>
                      </button>
                    </div>
                  ) : null}
                </li>
              ),
            )}
          </ul>
        )}

        {canManage ? (
          <form class="action-create" onSubmit={onSubmit}>
            <div class="field">
              <label class="field__label" htmlFor="new-action-desc">
                New action item
              </label>
              <textarea
                class="textarea"
                id="new-action-desc"
                rows={3}
                maxLength={1000}
                placeholder="What will the team do next?"
                value={newDescription}
                onInput={(event) => onNewDescriptionChange((event.target as HTMLTextAreaElement).value)}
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
                  onChange={(event) => onNewAssigneeChange((event.target as HTMLSelectElement).value)}
                >
                  <option value="" selected={!newAssignee}>
                    Unassigned
                  </option>
                  {detail.participants.map((participant) => (
                    <option value={participant.id} selected={newAssignee === participant.id}>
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
                  value={newDueDate}
                  onInput={(event) => onNewDueDateChange((event.target as HTMLInputElement).value)}
                />
              </div>
              <div class="field">
                <label class="field__label" htmlFor="new-action-feedback">
                  Related feedback
                </label>
                <select
                  class="select"
                  id="new-action-feedback"
                  onChange={(event) => onNewFeedbackIdChange((event.target as HTMLSelectElement).value)}
                >
                  <option value="" selected={!newFeedbackId}>
                    None
                  </option>
                  {detail.feedback.map((item) => (
                    <option value={item.id} selected={newFeedbackId === item.id}>
                      {item.content.length > 60 ? `${item.content.slice(0, 57)}…` : item.content}
                    </option>
                  ))}
                </select>
              </div>
            </div>
            <button class="btn btn--primary" type="submit" disabled={busy || !newDescription.trim()}>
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
