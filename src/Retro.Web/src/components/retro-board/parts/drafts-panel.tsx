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
  editPrivate: boolean;
  onStartEdit: (draft: FeedbackDraft) => void;
  onCancelEdit: () => void;
  onEditContentChange: (value: string) => void;
  onEditColumnChange: (columnId: string) => void;
  onEditAnonymousChange: (checked: boolean) => void;
  onEditPrivateChange: (checked: boolean) => void;
  onSave: (draft: FeedbackDraft) => void;
  onSaveAndPublish: (draft: FeedbackDraft) => void;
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
  editPrivate,
  onStartEdit,
  onCancelEdit,
  onEditContentChange,
  onEditColumnChange,
  onEditAnonymousChange,
  onEditPrivateChange,
  onSave,
  onSaveAndPublish,
  onDelete,
  onPublish,
  onPublishAll,
}: DraftsPanelProps) {
  const columnTitle = (columnId: string) =>
    columns.find((column) => column.id === columnId)?.title ?? 'Unknown tab';

  if (drafts.length === 0) {
    return (
      <section class="panel drafts-panel drafts-panel--empty" aria-label="My private drafts">
        <div class="drafts-panel__empty-row">
          <div class="drafts-panel__heading drafts-panel__heading--inline">
            <span class="eyebrow">Private notes</span>
            <h2>My private drafts</h2>
          </div>
          <div class="drafts-panel__meta">
            <span class="drafts-panel__empty-hint muted">
              {canEdit ? 'Save draft in the composer to keep an idea private.' : 'No private drafts.'}
            </span>
            <span class="badge drafts-panel__privacy">Only you can see these</span>
            <span class="badge">0</span>
          </div>
        </div>
      </section>
    );
  }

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
                      <div class="draft-edit__checks">
                        <label class="checkbox">
                          <input
                            type="checkbox"
                            checked={editAnonymous}
                            onChange={(event) => onEditAnonymousChange((event.target as HTMLInputElement).checked)}
                          />
                          <span>Anonymous when posted</span>
                        </label>
                        <label class="checkbox" title="Private feedback is excluded from the published summary">
                          <input
                            type="checkbox"
                            checked={editPrivate}
                            onChange={(event) => onEditPrivateChange((event.target as HTMLInputElement).checked)}
                          />
                          <span>Exclude from summary</span>
                        </label>
                      </div>
                    </div>
                    <div class="draft-edit__actions">
                      <button class="btn btn--small" type="button" disabled={busy} onClick={onCancelEdit}>
                        Cancel
                      </button>
                      <button class="btn btn--small" type="submit" disabled={busy || !editContent.trim()}>
                        Save draft
                      </button>
                      <button
                        class="btn btn--primary btn--small"
                        type="button"
                        disabled={busy || !editContent.trim() || !canPublish}
                        title={!canPublish ? 'Submissions are locked' : undefined}
                        onClick={() => onSaveAndPublish(draft)}
                      >
                        Post changes
                      </button>
                    </div>
                  </form>
                </li>
              ) : (
                <li class="draft-card" key={draft.id}>
                  <div class="draft-card__top">
                    <span class="draft-card__tab">{columnTitle(draft.columnId)}</span>
                    {draft.isAnonymous ? <span class="draft-card__anon">anonymous</span> : null}
                    {draft.isPrivate ? (
                      <span class="draft-card__summary-off" title="Excluded from the published summary">
                        Not in summary
                      </span>
                    ) : null}
                    <span class="draft-card__private">Private</span>
                  </div>
                  {canEdit ? (
                    <button
                      class="draft-card__edit-target"
                      type="button"
                      title="Click to edit draft"
                      aria-label="Edit draft"
                      onClick={() => onStartEdit(draft)}
                    >
                      <span class="draft-card__content">{draft.content}</span>
                    </button>
                  ) : (
                    <p class="draft-card__content">{draft.content}</p>
                  )}
                  <div class="draft-card__footer">
                    <span class="draft-card__time">Saved {formatDateTime(draft.updatedAt ?? draft.createdAt)}</span>
                    {canEdit ? (
                      <div class="draft-card__actions">
                        <button
                          class="icon-btn"
                          type="button"
                          title="Edit draft"
                          aria-label="Edit draft"
                          disabled={busy}
                          onClick={() => onStartEdit(draft)}
                        >
                          <svg class="icon-btn__icon" viewBox="0 0 24 24" aria-hidden="true">
                            <path d="M12 20h9" />
                            <path d="M16.5 3.5a2.12 2.12 0 0 1 3 3L7 19l-4 1 1-4Z" />
                          </svg>
                        </button>
                        <button
                          class="icon-btn icon-btn--danger"
                          type="button"
                          title="Delete draft"
                          aria-label="Delete draft"
                          disabled={busy}
                          onClick={() => onDelete(draft)}
                        >
                          <svg class="icon-btn__icon" viewBox="0 0 24 24" aria-hidden="true">
                            <path d="M3 6h18" />
                            <path d="M8 6V4h8v2" />
                            <path d="M19 6l-1 14H6L5 6" />
                            <path d="M10 11v6" />
                            <path d="M14 11v6" />
                          </svg>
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
