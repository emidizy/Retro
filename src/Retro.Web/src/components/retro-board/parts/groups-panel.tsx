import { Fragment, h } from '@stencil/core';
import type { FeedbackGroup } from '../../../models/feedback';
import type { RetrospectiveColumn, RetrospectiveDetail } from '../../../models/retrospectives';
import { groupCount } from '../retro-board-state';

export interface GroupsPanelProps {
  detail: RetrospectiveDetail;
  columns: RetrospectiveColumn[];
  hasParticipant: boolean;
  busy: boolean;
  newGroupTitle: string;
  newGroupColumnId: string;
  editingGroupId: string | null;
  editGroupTitle: string;
  onNewGroupTitleChange: (value: string) => void;
  onNewGroupColumnChange: (columnId: string) => void;
  onEditGroupTitleChange: (value: string) => void;
  onSubmit: (event: Event) => void;
  onStartEdit: (group: FeedbackGroup) => void;
  onCancelEdit: () => void;
  onSave: (group: FeedbackGroup) => void;
  onDelete: (group: FeedbackGroup) => void;
}

export function renderGroupsPanel({
  detail,
  columns,
  hasParticipant,
  busy,
  newGroupTitle,
  newGroupColumnId,
  editingGroupId,
  editGroupTitle,
  onNewGroupTitleChange,
  onNewGroupColumnChange,
  onEditGroupTitleChange,
  onSubmit,
  onStartEdit,
  onCancelEdit,
  onSave,
  onDelete,
}: GroupsPanelProps) {
  const canManage = hasParticipant && detail.status === 'Discussing';
  const columnTitle = (columnId: string) =>
    columns.find((column) => column.id === columnId)?.title ?? 'Unknown tab';

  return (
    <section class="panel board-side">
      <div class="panel__header">
        <h2>Groups</h2>
        <span class="badge">{detail.groups.length}</span>
      </div>
      <div class="panel__body">
        {detail.groups.length === 0 ? (
          <p class="muted">
            {canManage
              ? 'Create a group or drag one card onto another to start grouping.'
              : 'Group related feedback during the discussion stage.'}
          </p>
        ) : (
          <Fragment>
            {canManage ? <p class="muted group-drop-hint">Drag a card onto a group to add it.</p> : null}
            <ul class="group-list">
              {detail.groups.map((group) => (
                <li class="group-row" data-group-id={group.id} key={group.id}>
                {editingGroupId === group.id ? (
                  <div class="inline-form group-row__edit">
                    <label class="visually-hidden" htmlFor={`group-${group.id}`}>
                      Group title
                    </label>
                    <input
                      class="input"
                      id={`group-${group.id}`}
                      type="text"
                      maxLength={200}
                      value={editGroupTitle}
                      onInput={(event) => onEditGroupTitleChange((event.target as HTMLInputElement).value)}
                    />
                    <button class="btn btn--primary btn--small" type="button" disabled={busy} onClick={() => onSave(group)}>
                      Save
                    </button>
                    <button class="btn btn--small" type="button" onClick={onCancelEdit}>
                      Cancel
                    </button>
                  </div>
                ) : (
                  <Fragment>
                    <div class="group-row__info">
                      <strong>{group.title}</strong>
                      <span class="muted">
                        {columnTitle(group.columnId)} · {groupCount(detail, group.id)} feedback items
                      </span>
                    </div>
                    {canManage ? (
                      <div class="group-row__buttons">
                        <button class="btn btn--small" type="button" onClick={() => onStartEdit(group)}>
                          Rename
                        </button>
                        <button class="btn btn--small btn--danger" type="button" disabled={busy} onClick={() => onDelete(group)}>
                          Delete
                        </button>
                      </div>
                    ) : null}
                  </Fragment>
                )}
                </li>
              ))}
            </ul>
          </Fragment>
        )}

        {canManage ? (
          <form class="inline-form group-create" onSubmit={onSubmit}>
            <label class="visually-hidden" htmlFor="new-group-column">
              Group tab
            </label>
            <select
              class="select"
              id="new-group-column"
              onChange={(event) => onNewGroupColumnChange((event.target as HTMLSelectElement).value)}
            >
              {columns.map((column) => (
                <option value={column.id} selected={newGroupColumnId === column.id}>
                  {column.title}
                </option>
              ))}
            </select>
            <label class="visually-hidden" htmlFor="new-group">
              New group title
            </label>
            <input
              class="input"
              id="new-group"
              type="text"
              maxLength={200}
              placeholder="New group title"
              value={newGroupTitle}
              onInput={(event) => onNewGroupTitleChange((event.target as HTMLInputElement).value)}
            />
            <button class="btn btn--primary" type="submit" disabled={busy || !newGroupTitle.trim()}>
              Add group
            </button>
          </form>
        ) : null}
      </div>
    </section>
  );
}
