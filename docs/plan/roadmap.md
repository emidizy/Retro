# Retro — Post-MVP Feature Plan

## Confirmed decisions

1. **Custom tabs:** only the facilitator can add, rename, and delete tabs.
2. **Plan gating:** Pro only for custom tab management and for renaming/deleting template-provided tabs. Free keeps template tabs fixed.
3. **Reordering tabs:** available to any participant (and facilitator); order is shared board state and synced in realtime.
4. **Deleting a non-empty tab:** require explicit confirmation. Cards are never moved automatically; the user is responsible for moving cards manually before deleting.
5. **Private drafts:** participants decide when to publish their own entries. There is no facilitator reveal phase.
6. **Templates:** template selection seeds the initial tabs and remains stored as the session's template type.

---

## Shared foundation: dynamic retrospective columns

Custom tabs and tab ordering require replacing the fixed `FeedbackCategory` enum on feedback with per-retrospective columns.

### Data model

- New `RetrospectiveColumn` entity:
  - `Id`
  - `RetrospectiveId`
  - `Title`
  - `Position`
  - optional `Accent`/colour key
- On retrospective creation, seed columns from the template:
  - Classic: What went well / What didn't go well / Improvement
  - StartStopContinue: Start / Stop / Continue
  - FourLs: Liked / Learned / Lacked / Longed for
- `FeedbackItem.Category` becomes `FeedbackItem.ColumnId` (FK to `RetrospectiveColumn`).
- Keep `RetrospectiveTemplate` for template origin and default seeding.
- Migration strategy for existing data:
  1. Create `RetrospectiveColumns`.
  2. Seed rows for every existing retrospective from its template.
  3. Add `FeedbackItems.ColumnId`, backfill from the old category values.
  4. Drop the old category column and `CK_FeedbackItems_Category` constraint.
  5. Add indexes for `(RetrospectiveId, Position)`.

### API/DTO changes

- `RetrospectiveDetailDto` returns ordered `columns`.
- `FeedbackDto` returns `columnId` instead of `category`.
- Create/move feedback requests accept `columnId`.
- Summary returns ordered category sections by column (`columnId`, `title`, `position`, `items`).
- Markdown/CSV exports use column order and column titles.

---

## 1 & 2. Custom tabs and tab reordering

### Permissions and plan rules

- Add/rename/delete tabs: facilitator only.
- Free plan: template tabs only, fixed titles; reordering still allowed.
- Pro plan: add custom tabs, rename/delete custom tabs, rename/delete template tabs, reorder all tabs.
- Reorder tabs: any session participant (shared order, broadcast in realtime).
- Allowed stages: Draft / Collecting / Discussing; changes blocked after Completed.
- Validation: non-empty title, max title length (~60), max columns (~10), case-insensitive unique titles per retrospective.
- Tab deletion:
  - Empty tab: delete after confirmation.
  - Non-empty tab: API returns `409 Conflict` with the feedback count; UI confirms and tells the facilitator to move cards manually first. No automatic re-assignment.

### API

- `POST /api/retrospectives/{id}/columns` — add custom tab (facilitator + Pro)
- `PUT /api/columns/{id}` — rename tab (facilitator + Pro for custom tabs; decide whether renaming template tabs is allowed)
- `DELETE /api/columns/{id}` — delete (empty only; 409 when cards remain)
- `PUT /api/retrospectives/{id}/columns/order` — ordered column IDs; validates exact set, updates positions in one transaction

### Realtime

- New events:
  - `ColumnCreated`
  - `ColumnUpdated`
  - `ColumnDeleted`
  - `ColumnsReordered`
- Add to `IRetrospectiveNotifier`, `SignalRRetrospectiveNotifier`, and frontend `realtimeEvents`.

### Frontend

- Board columns, composer tabs, move dropdown, summary sections and exports all derive from `detail.columns`.
- Facilitator controls: add tab, rename, delete, drag handle to reorder.
- Keyboard/button fallback for reordering and accessible delete confirmation.
- Handle variable column counts responsively (4+ columns.

---

## 3. Drag-and-drop card grouping

### Behaviour

- Drag card onto a group in the Groups panel → assign card to that group (reuses move endpoint).
- Drag card onto another card:
  - target ungrouped → create a group containing both cards;
  - target grouped → add dragged card to that group.
- Drag card to an ungroup area / column header → remove from group (existing `removeFromGroup`).
- Grouping stays restricted to the `Discussing` stage.
- Existing select controls remain as accessible fallback; add keyboard actions.
- Drag behaviour works on pointer/touch devices; no card reordering within columns unless added separately (`FeedbackItem.Position`).

### Backend

- Reuse existing `MoveAsync` for card→group and ungroup.
- Add atomic endpoint for card→card grouping:
  - `POST /api/feedback/{feedbackId}/group-with`
  - Body: `{ "targetFeedbackId": "..." }`
  - Returns group + moved feedback IDs.
  - Broadcasts `FeedbackGroupCreated` (when new) and `FeedbackMoved`.
- Validate: same retrospective, both feedback items published (not drafts), caller is a participant, session Discussing.

---

## 4. Private participant drafts

Use a separate `FeedbackDraft` entity so drafts cannot leak into counts, summaries, exports, or realtime broadcasts.

### Entity

- `FeedbackDraft`:
  - `Id`
  - `RetrospectiveId`
  - `ParticipantId`
  - `ColumnId`
  - `Content`
  - `IsAnonymous`
  - `CreatedAt`, `UpdatedAt`

### API (participant auth only)

- `GET /api/retrospectives/{id}/drafts` — caller's own drafts
- `POST /api/retrospectives/{id}/drafts` — create draft
- `PUT /api/drafts/{id}` — edit own draft
- `DELETE /api/drafts/{id}` — delete own draft
- `POST /api/drafts/{id}/publish` — atomically create published `FeedbackItem`, delete draft, return feedback DTO, broadcast `FeedbackCreated`

### Privacy and rules

- Only the author can read/edit/delete/publish a draft.
- Facilitator cannot see other participants' drafts.
- Drafts never appear in feedback lists, summary, exports, metrics, or SignalR broadcasts.
- Publishing validates: active stage, feedback not locked, column belongs to retrospective, duplicate content, anonymity rules.
- Draft creation/editing allowed while Collecting/Discussing; completed sessions leave drafts readable to the author but not publishable.

### Frontend

- "My private drafts" panel near composer: create/save, list own drafts, edit/delete/publish.
- Clear private indicator; drafts excluded from participant counts.
- Publishing relies on existing realtime `FeedbackCreated` event.

---

## 5. Grouped card presentation / review mode

Participants group related cards within a tab. During the retrospective, the presenter uses a review/presentation view to drive the discussion.

### Proposed design

- **Groups are scoped to a tab** (`FeedbackGroup.ColumnId`): cards in a group belong to the same tab; dragging cards between tabs/groups follows the existing move rules.
- **Presentation/review mode** during `Discussing`:
  - Shows grouped cards per tab (existing board data; no new persistence required for the base view).
  - Presenter controls:
    - Filter board by participant (show only cards authored by a selected participant, or `All`); the filter applies across **every tab**.
    - "Pick random speaker" button selects a participant from those whose non-anonymous cards are currently visible; presenter can exclude already-spoken participants.
    - Resume/normal board view at any time.
  - Participants see the same filtered board and random selection in realtime.
- **Anonymous cards:** cannot be attributed to a participant; they remain visible under `All` / an `Anonymous` bucket and are excluded from participant filtering and speaker picker.
- No group comments/notes in the MVP unless requested; review mode is a presentation/filtering layer over groups and cards.

**Open questions:**
- Should the random speaker picker draw from participants with cards in the current tab, or across all visible tabs?
- Are written group comments/notes still wanted, or is spoken discussion enough?

**Design exploration:** see `docs/design/kanban-motion-lab.html` for an interactive motion/design prototype covering tab reordering, card grouping, cross-tab participant filtering, random speaker selection, and the ice-breaker interstitial.

---

## 6. Ice breaker session

Goal: team takes turns speaking about a random topic while the facilitator transitions the session from `Collecting` to `Discussing`.

### Proposed design: interstitial ice-breaker page

- **Lifecycle:** `Collecting` → **`IceBreaker`** → `Discussing`. Clicking "Move to discussion" opens a shared ice-breaker page instead of jumping straight to discussion.
- **Skip option:** the page has a prominent "Skip ice breaker" action that transitions immediately to `Discussing`; presenter may also have a per-session setting to bypass it.
- **Page content:**
  - random topic from a curated list, with "Next topic"
  - current speaker / turn order based on joined participants
  - optional countdown timer per speaker
  - facilitator controls: Next speaker, Next topic, Finish / Skip
- **Realtime:** new SignalR events for ice-breaker state (`IceBreakerTopicChanged`, `IceBreakerSpeakerChanged`, or included in `RetrospectiveStatusChanged` payloads), so all participants see the same page.
- **Persistence:** status `IceBreaker` stored on the retrospective (requires enum/check-constraint migration); current topic/speaker can be persisted or kept ephemeral in a server-side session state for reconnect recovery.
- **Topics:** curated list initially; custom topic pools can be a later Pro feature.

### Open questions

- Turn order: join order, random order, or facilitator-controlled next speaker?
- Should the ice breaker page have a timer, and should speakers be able to skip their turn?
- Should topics be curated-only for MVP, or editable by facilitator/Pro?

---

## Design direction (selected)

- **Retro ink** chosen as the visual direction: keep the existing paper/ink palette, typography, and softer surfaces; apply the fluid motion system (FLIP reorder/filter/group transitions, drag lift, spring arrivals, reduced-motion and keyboard fallbacks) from `docs/design/kanban-motion-lab.html`.
- Cobalt direction remains in the lab only for comparison.

## Suggested delivery order

1. **Dynamic columns foundation + custom tabs/reorder (1 & 2)** — schema migration, API/DTO/realtime, Pro gating for tab management, facilitator controls, any-participant reorder, delete protection, tests.
2. **Private drafts (4)** — separate entity/API, privacy tests, draft UI.
3. **Drag-and-drop grouping (3)** — atomic group-with endpoint, tab-scoped groups, DnD UI + accessibility fallback.
4. **Grouped card presentation/review mode (5)** — presenter filter by participant + random speaker picker, realtime sync.
5. **Ice breaker (6)** — `IceBreaker` interstitial stage between Collecting and Discussing with skip.

## Open decisions

1. Should the random speaker picker select from participants with cards in the active tab, all visible cards across tabs, or all participants?
2. Are written group comments/notes still needed, or is spoken discussion enough?
3. Ice breaker: turn order (join order/random/facilitator), timer, and curated vs custom topics.
