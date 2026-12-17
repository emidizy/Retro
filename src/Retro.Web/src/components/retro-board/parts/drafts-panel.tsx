import { h } from '@stencil/core';
import type { FeedbackDraft } from '../../../models/drafts';
import type { RetrospectiveColumn, RetrospectiveDetail } from '../../../models/retrospectives';
import { formatDateTime } from '../../../utils/format';

export interface DraftsPanelProps {
  detail: RetrospectiveDetail;
  drafts: FeedbackDraft[];
  columns: RetrospectiveColumn[];
  canEdit: boolean;
  canPublish: boolean;
  busy: boolean;
  editingDraftId: string | null;
  editContent: string;
  editColumnId: string;
  editAnonymous: boolean;
  onStartEdit: (draft: FeedbackDraft) => void;
  onCancelEdit: () => void;
  onEditContentChange: (value: string) => void;
  onEditColumnChange: (columnId: string) => void;
  onEditAnonymousChange: (checked: boolean) => void;
  onSave: (draft: FeedbackDraft) => void;
  onDelete: (draft: FeedbackDraft) => void;
  onPublish: (draft: FeedbackDraft) => void;
  onPublishAll: () => void;
}

export function renderDraftsPanel({
  drafts,
  columns,
  canEdit,
  canPublish,
  busy,
  editingDraftId,
  editContent,
  editColumnId,
  editAnonymous,
  onStartEdit,
  onCancelEdit,
  onEditContentChange,
  onEditColumnChange,
  onEditAnonymousChange,
  onSave,
  onDelete,
  onPublish,
  onPublishAll,
}: DraftsPanelProps) {
  const columnTitle = (columnId: string) =>
    columns.find((column) => column.id === columnId)?.title ?? 'Unknown tab';

  return (
    <section class="panel drafts-panel" aria-label="My private drafts">
      <div class="panel__header drafts-panel__header">
        <div class="drafts-panel__heading">
          <p class="eyebrow">Private notes</p>
          <h2>My private drafts</h2>
        </div>
        <div class="drafts-panel__meta">
          <span class="badge drafts-panel__privacy">Only you can see these</span>
          <span class="badge">{drafts.length}</span>
          {drafts.length > 1 ? (
            <button
              class="btn btn--primary btn--small"
              type="button"
              disabled={busy || !canPublish}
              title={!canPublish ? 'Submissions are locked' : undefined}
              onClick={onPublishAll}
            >
              Post all drafts
            </button>
          ) : null}
        </div>
      </div>
      <div class="panel__body">
        {drafts.length === 0 ? (
          <p class="drafts-panel__empty muted">
            {canEdit
              ? 'Nothing here yet. Use Save draft in the composer to keep an idea private until you are ready to post it.'
              : 'No private drafts.'}
          </p>
        ) : (
          <ul class="draft-list">
            {drafts.map((draft) =>
              editingDraftId === draft.id ? (
                <li class="draft-card draft-card--editing" key={draft.id}>
                  <form
                    class="draft-edit"
                    onSubmit={(event) => {
                      event.preventDefault();
                      onSave(draft);
                    }}
                  >
                    <label class="visually-hidden" htmlFor={`draft-edit-${draft.id}`}>
                      Edit draft
                    </label>
                    <textarea
                      class="textarea draft-edit__input"
                      id={`draft-edit-${draft.id}`}
                      maxLength={2000}
                      value={editContent}
                      onInput={(event) => onEditContentChange((event.target as HTMLTextAreaElement).value)}
                    />
                    <div class="draft-edit__row">
                      <label class="draft-edit__field">
                        <span class="field__label">Tab</span>
                        <select
                          class="select"
                          disabled={busy}
                          onChange={(event) => onEditColumnChange((event.target as HTMLSelectElement).value)}
                        >
                          {columns.map((column) => (
                            <option value={column.id} selected={editColumnId === column.id}>
                              {column.title}
                            </option>
                          ))}
                        </select>
                      </label>
                      <label class="checkbox">
                        <input
                          type="checkbox"
                          checked={editAnonymous}
                          onChange={(event) => onEditAnonymousChange((event.target as HTMLInputElement).checked)}
                        />
                        <span>Anonymous when posted</span>
                      </label>
                    </div>
                    <div class="draft-edit__actions">
                      <button class="btn btn--primary btn--small" type="submit" disabled={busy || !editContent.trim()}>
                        Save draft
                      </button>
                      <button class="btn btn--small" type="button" disabled={busy} onClick={onCancelEdit}>
                        Cancel
                      </button>
                    </div>
                  </form>
                </li>
              ) : (
                <li class="draft-card" key={draft.id}>
                  <div class="draft-card__top">
                    <span class="draft-card__tab">{columnTitle(draft.columnId)}</span>
                    {draft.isAnonymous ? <span class="draft-card__anon">anonymous</span> : null}
                    <span class="draft-card__private">Private</span>
                  </div>
                  <p class="draft-card__content">{draft.content}</p>
                  <div class="draft-card__footer">
                    <span class="draft-card__time">Saved {formatDateTime(draft.updatedAt ?? draft.createdAt)}</span>
                    {canEdit ? (
                      <div class="draft-card__actions">
                        <button class="btn btn--small" type="button" disabled={busy} onClick={() => onStartEdit(draft)}>
                          Edit
                        </button>
                        <button
                          class="btn btn--small btn--danger"
                          type="button"
                          disabled={busy}
                          onClick={() => onDelete(draft)}
                        >
                          Delete
                        </button>
                        <button
                          class="btn btn--primary btn--small"
                          type="button"
                          disabled={busy || !canPublish}
                          title={!canPublish ? 'Submissions are locked' : undefined}
                          onClick={() => onPublish(draft)}
                        >
                          Post to board
                        </button>
                      </div>
                    ) : null}
                  </div>
                </li>
              ),
            )}
          </ul>
        )}

        {!canEdit && drafts.length > 0 ? (
          <p class="drafts-panel__note muted">
            This retrospective is complete. Your drafts stay private and read-only.
          </p>
        ) : null}
        {canEdit && !canPublish ? (
          <p class="drafts-panel__note muted">
            Submissions are locked. You can still edit or delete drafts, but posting to the board is disabled.
          </p>
        ) : null}
      </div>
    </section>
  );
}
