# Team Retrospective Tool — MVP Implementation Plan

**Document type:** Technical implementation specification  
**Release:** MVP v1  
**Primary objective:** Deliver a lightweight, real-time collaborative retrospective application for software development teams.

---

# 1. Product Overview

## 1.1 Vision

Build a simple, affordable, real-time retrospective tool that allows software development teams to conduct collaborative sprint retrospectives.

The application should allow participants to contribute feedback simultaneously, group related observations, react and vote on feedback, discuss improvements, and agree on actionable tasks.

After the retrospective, the facilitator should be able to generate and export a structured session summary.

The product should prioritize simplicity, usability, low infrastructure costs and minimal configuration.

## 1.2 Target Users

- Software development teams.
- Scrum teams.
- Engineering managers.
- Scrum masters and retrospective facilitators.
- Distributed and remote teams.

## 1.3 Core Product Principles

1. Real-time collaboration is fundamental.
2. The interface should be simple and text-focused.
3. Participants should be able to join through an invitation link.
4. Feedback can be submitted anonymously.
5. The facilitator controls the retrospective lifecycle.
6. Retrospective summaries should be generated from structured session data.
7. Infrastructure and operational complexity should remain minimal.

---

# 2. MVP Scope

## 2.1 Features Included

### Authentication and workspace management

- Google authentication.
- User registration.
- Automatic personal workspace creation.
- Workspace membership.
- Team creation and management.
- Basic workspace roles.

### Retrospective management

- Create retrospective sessions.
- Select a retrospective template.
- Generate an invitation link.
- Join an active retrospective.
- View previous retrospectives.
- Manage session lifecycle.

### Live retrospective board

- Four default feedback categories:
  - What went well?
  - What didn't go well?
  - Ideas for improvement.
  - Action items.
- Submit feedback.
- Edit and delete feedback.
- Anonymous feedback.
- Real-time feedback updates.
- Group related feedback.
- Move feedback between categories.
- Emoji reactions.
- Voting.

### Facilitation

- Start and end retrospective sessions.
- Control session stages.
- Lock feedback submissions.
- Manage feedback groups.
- Create action items.
- Assign action items to participants.

### Summary and export

- Generate structured retrospective summaries.
- Show key feedback and voting results.
- Show grouped discussion topics.
- Show agreed action items.
- Export summaries as Markdown.
- Export feedback and action items as CSV.
- Provide browser-friendly printing for PDF output.

### Subscription foundation

- Free and Pro plan definitions.
- Basic plan enforcement.
- Free-plan limits.
- Manual subscription upgrades initially.

## 2.2 Explicitly Out of Scope

Do not implement the following in the first release:

- AI-generated summaries.
- Jira integration.
- Slack integration.
- Microsoft Teams integration.
- Advanced analytics.
- Organization-wide reporting.
- Custom template creation.
- Multiple authentication providers.
- Payment processing and automated billing.
- Complex permission systems.
- Multi-instance SignalR scaling.
- File and image attachments.

These features can be considered after validating the initial product.

---

# 3. Technology Stack

Use a straightforward architecture that minimizes development and operational complexity.

| Component | Technology |
|---|---|
| Backend | ASP.NET Core 10 |
| Language | C# |
| Database | PostgreSQL |
| ORM | Entity Framework Core |
| Frontend | Stencil |
| Real-time communication | ASP.NET Core SignalR |
| Authentication | Google OAuth / OpenID Connect |
| Hosting | Low-cost managed application hosting |
| Database hosting | Managed PostgreSQL |
| Version control | Git |

## 3.1 Architecture

Use a modular monolith.

Avoid microservices, message brokers and unnecessary infrastructure.

Suggested solution structure:

```text
src/
  Retro.Web/
    Controllers/
    Hubs/
    Middleware/
    Authentication/
    wwwroot/

  Retro.Application/
    Workspaces/
    Teams/
    Retrospectives/
    Feedback/
    Reactions/
    Voting/
    ActionItems/
    Summaries/

  Retro.Domain/
    Entities/
    Enums/
    ValueObjects/

  Retro.Infrastructure/
    Persistence/
    Authentication/
    Services/

tests/
  Retro.UnitTests/
  Retro.IntegrationTests/
```

Keep business logic out of controllers and SignalR hubs.

Controllers should handle HTTP requests, application services should implement use cases, and hubs should handle real-time connections and event broadcasting.

Do not introduce unnecessary abstractions or generic repositories.

---

# 4. Domain Model

The initial domain model should support multiple workspaces, teams and retrospective sessions.

## 4.1 User

Represents an authenticated application user.

```text
User
----
Id
Email
DisplayName
ProfileImageUrl
ExternalProvider
ExternalProviderId
CreatedAt
```

Requirements:

- Google authentication.
- Unique email address.
- Stable internal user ID.
- No local password management required initially.

## 4.2 Workspace

Represents a personal or company workspace.

```text
Workspace
---------
Id
Name
OwnerUserId
Plan
CreatedAt
```

A workspace is the billing and subscription boundary.

## 4.3 WorkspaceMember

Represents workspace membership.

```text
WorkspaceMember
---------------
Id
WorkspaceId
UserId
Role
JoinedAt
```

Initial roles:

- Owner
- Admin
- Member

## 4.4 Team

Represents a team within a workspace.

```text
Team
----
Id
WorkspaceId
Name
CreatedAt
```

A team owns retrospective sessions.

## 4.5 Retrospective

Represents a retrospective session.

```text
Retrospective
-------------
Id
TeamId
Title
TemplateType
Status
CreatedByUserId
StartsAt
CompletedAt
CreatedAt
UpdatedAt
```

Initial statuses:

- Draft
- Collecting
- Discussing
- Completed

The facilitator controls lifecycle transitions.

## 4.6 RetrospectiveParticipant

Represents a participant in a retrospective.

```text
RetrospectiveParticipant
------------------------
Id
RetrospectiveId
UserId (nullable)
DisplayName
IsAnonymous
JoinedAt
LastSeenAt
```

This allows authenticated and anonymous participants.

A participant must have a stable participant ID for the duration of a session, including when anonymous.

Do not use the feedback author's displayed identity as the participant's authorization identity.

## 4.7 FeedbackItem

Represents an individual observation submitted by a participant.

```text
FeedbackItem
------------
Id
RetrospectiveId
ParticipantId
Content
Category
GroupId (nullable)
IsAnonymous
CreatedAt
UpdatedAt
```

Categories:

- WentWell
- DidNotGoWell
- Improvement

Requirements:

- Participants can submit feedback during the permitted stages.
- Authors can edit and delete their own feedback.
- Facilitators can moderate feedback.
- Feedback changes are broadcast to connected participants.
- Anonymous feedback must not expose author identity to other participants.

## 4.8 FeedbackGroup

Represents a collection of related feedback items.

```text
FeedbackGroup
-------------
Id
RetrospectiveId
Title
CreatedByParticipantId
CreatedAt
UpdatedAt
```

Requirements:

- Create groups.
- Rename groups.
- Move feedback into groups.
- Remove feedback from groups.
- Delete empty groups.

Feedback items should belong to at most one group.

## 4.9 Reaction

Represents an emoji reaction to feedback.

```text
Reaction
--------
Id
FeedbackItemId
ParticipantId
ReactionType
CreatedAt
```

Suggested reactions:

- 👍
- ❤️
- 👀
- 🎉

Enforce uniqueness for:

```text
FeedbackItemId + ParticipantId + ReactionType
```

Participants can add or remove their reactions.

## 4.10 Vote

Represents a participant's vote on feedback.

```text
Vote
----
Id
FeedbackItemId
ParticipantId
CreatedAt
```

Requirements:

- Each participant can vote on a feedback item once.
- Voting limits are configurable per retrospective.
- Initial default: three votes per participant.
- Participants can remove votes.
- Vote counts update in real time.

Enforce a unique constraint on:

```text
FeedbackItemId + ParticipantId
```

## 4.11 ActionItem

Represents an agreed improvement.

```text
ActionItem
----------
Id
RetrospectiveId
FeedbackItemId (nullable)
Description
AssignedToParticipantId (nullable)
DueDate (nullable)
Status
CreatedAt
UpdatedAt
```

Initial statuses:

- Open
- InProgress
- Completed

Action items can optionally reference the feedback that generated them.

---

# 5. Retrospective Lifecycle

Implement a simple, facilitator-controlled lifecycle.

## 5.1 Draft

The facilitator creates a retrospective.

Available operations:

- Edit title.
- Select template.
- Generate invitation link.
- Start session.

## 5.2 Collecting

Participants can:

- Join the session.
- Submit feedback.
- Edit their feedback.
- Delete their feedback.
- View other feedback.

The facilitator can:

- Moderate feedback.
- Move to the discussion stage.

## 5.3 Discussing

Participants can:

- Group feedback.
- Move feedback between categories.
- Vote.
- React.
- View updated vote and reaction counts.

The facilitator can:

- Manage groups.
- Create action items.
- Assign action items.
- Lock further feedback submissions.
- Complete the session.

## 5.4 Completed

The session becomes read-only.

Available operations:

- View feedback.
- View groups.
- View votes and reactions.
- View action items.
- Generate summary.
- Export summary.
- View session history.

Do not allow normal participants to modify completed sessions.

---

# 6. Real-Time Collaboration

SignalR is required for the initial product.

## 6.1 Architecture

Use one SignalR group per retrospective.

```text
retrospective:{retrospectiveId}
```

When a participant joins:

1. Validate retrospective access.
2. Register the participant.
3. Add the connection to the corresponding SignalR group.
4. Update participant presence.

## 6.2 Real-Time Events

Implement the following server-to-client events:

```text
ParticipantJoined
ParticipantLeft

FeedbackCreated
FeedbackUpdated
FeedbackDeleted

FeedbackGroupCreated
FeedbackGroupUpdated
FeedbackGroupDeleted
FeedbackMoved

ReactionAdded
ReactionRemoved

VoteAdded
VoteRemoved

ActionItemCreated
ActionItemUpdated
ActionItemDeleted

RetrospectiveStatusChanged
```

Use consistent event payloads.

For example:

```json
{
  "feedbackItemId": "uuid",
  "retrospectiveId": "uuid",
  "content": "Improve integration testing",
  "category": "Improvement",
  "groupId": null,
  "createdAt": "2026-12-17T10:00:00Z"
}
```

## 6.3 Mutation Strategy

Use REST endpoints for application mutations.

Use SignalR for broadcasting persisted changes.

Example flow:

```text
Client
  |
  | POST /api/feedback
  v
API
  |
  | Validate authorization
  | Validate session state
  | Persist feedback
  |
  v
Database
  |
  | Successful commit
  v
SignalR
  |
  | Broadcast FeedbackCreated
  v
Connected participants
```

Important requirements:

- Persist changes before broadcasting.
- Never trust client-supplied participant or workspace IDs.
- Validate membership on every mutation.
- Use server-generated timestamps.
- Broadcast only to the appropriate retrospective group.
- Handle duplicate submissions where appropriate.
- Reconcile the client board with server state after reconnecting.

## 6.4 Initial Infrastructure Constraints

The first release should support one application instance.

Do not introduce Redis backplanes or distributed messaging.

SignalR should not be responsible for storing application state.

When a participant reconnects, retrieve the latest retrospective state through the API.

---

# 7. Application API

Use REST endpoints for normal application operations.

Suggested endpoints:

## Authentication and workspace

```text
GET    /api/me

GET    /api/workspaces
POST   /api/workspaces

GET    /api/workspaces/{id}
GET    /api/workspaces/{id}/members
```

## Teams

```text
GET    /api/teams
POST   /api/teams

GET    /api/teams/{id}
PUT    /api/teams/{id}
DELETE /api/teams/{id}
```

## Retrospectives

```text
GET    /api/teams/{teamId}/retrospectives

POST   /api/teams/{teamId}/retrospectives

GET    /api/retrospectives/{id}

POST   /api/retrospectives/{id}/start

POST   /api/retrospectives/{id}/discuss

POST   /api/retrospectives/{id}/complete

GET    /api/retrospectives/{id}/participants
```

## Feedback

```text
GET    /api/retrospectives/{id}/feedback

POST   /api/retrospectives/{id}/feedback

PUT    /api/feedback/{id}

DELETE /api/feedback/{id}

POST   /api/feedback/{id}/move
```

## Groups

```text
POST   /api/retrospectives/{id}/groups

PUT    /api/groups/{id}

DELETE /api/groups/{id}

POST   /api/groups/{id}/feedback
```

## Reactions and votes

```text
POST   /api/feedback/{id}/reactions

DELETE /api/feedback/{id}/reactions/{type}

POST   /api/feedback/{id}/votes

DELETE /api/feedback/{id}/votes
```

## Action items

```text
GET    /api/retrospectives/{id}/actions

POST   /api/retrospectives/{id}/actions

PUT    /api/actions/{id}

DELETE /api/actions/{id}
```

## Summary and export

```text
GET    /api/retrospectives/{id}/summary

GET    /api/retrospectives/{id}/export/markdown

GET    /api/retrospectives/{id}/export/csv
```

These are suggested endpoint contracts. Adjust naming and HTTP semantics consistently during implementation.

---

# 8. Summary Generation

Summary generation is an important part of the product.

The first version should use deterministic generation rather than AI.

## 8.1 Summary Structure

Generate the following information:

```text
Retrospective Summary

Session Information
- Team
- Session title
- Date
- Number of participants

What Went Well
- Feedback items
- Most popular observations

Challenges
- Feedback items
- Most voted problems

Improvement Opportunities
- Feedback items
- Grouped topics

Discussion Highlights
- Most voted feedback
- Most reacted feedback
- Grouped feedback

Agreed Action Items
- Description
- Owner
- Due date
- Status

Statistics
- Total feedback items
- Total votes
- Total reactions
- Number of groups
- Number of action items
```

## 8.2 Generation Strategy

Create a summary service that reads the completed retrospective and its related data.

Example:

```csharp
public interface IRetrospectiveSummaryService
{
    Task<RetrospectiveSummary> GenerateAsync(
        Guid retrospectiveId,
        CancellationToken cancellationToken);
}
```

The service should:

1. Load retrospective information.
2. Load participants.
3. Load feedback.
4. Load groups.
5. Load votes and reactions.
6. Load action items.
7. Aggregate the information.
8. Return a structured summary.

Do not require a separate summary table initially.

The summary can be generated on demand from the completed session.

If summaries are later made editable or require historical snapshots, introduce persistence in a subsequent release.

---

# 9. Export

Implement two export formats initially.

## 9.1 Markdown

Generate a Markdown document containing the complete retrospective summary.

Requirements:

- Clear headings.
- Feedback grouped by category.
- Grouped observations.
- Voting information.
- Action items and owners.
- Session metadata.

The export should be suitable for GitHub, GitLab, Notion and internal documentation.

## 9.2 CSV

Provide CSV export for:

- Feedback items.
- Categories.
- Groups.
- Vote counts.
- Reaction counts.
- Action items.
- Owners.
- Due dates.
- Status.

Use proper CSV escaping and UTF-8 encoding.

## 9.3 PDF

Do not implement a dedicated PDF-generation engine in the MVP.

Provide a print-friendly summary page using CSS print styles and browser printing.

---

# 10. Frontend Requirements

Keep the frontend lightweight.

Use HTML, CSS and JavaScript without introducing a large frontend framework unless implementation requires it.

## 10.1 Main Screens

Implement the following:

1. Login page.
2. Workspace dashboard.
3. Team management.
4. Retrospective creation.
5. Retrospective board.
6. Retrospective summary.
7. Session history.

## 10.2 Retrospective Board

The board is the most important screen.

It should include:

Header:
- Retrospective title.
- Team name.
- Session status.
- Participant presence.
- Facilitator controls.

Board:
- Three feedback categories.
- Feedback cards.
- Feedback groups.
- Reactions.
- Vote counts.
- Add feedback controls.

Footer or separate panel:
- Action items.
- Session controls.

## 10.3 User Experience

Requirements:

- Responsive layout.
- Clear visual distinction between categories.
- Simple text-based feedback cards.
- Immediate feedback after user actions.
- Visible participant presence.
- Loading and error states.
- Confirmation before destructive actions.
- Clear indication when a session is completed.

Drag-and-drop is optional. If it creates implementation complexity, provide simple move/group controls instead.

---

# 11. Authentication and Security

Security must not be sacrificed for speed.

## 11.1 Authentication

- Google OAuth/OpenID Connect.
- Secure authentication cookies.
- HTTPS only in production.
- Proper cookie settings.
- CSRF protection for cookie-authenticated mutations.

## 11.2 Authorization

Enforce authorization on the backend.

A user must not be able to access another workspace's data by changing an identifier in a URL.

Validate:

- Workspace membership.
- Team membership or access rights.
- Retrospective access.
- Participant ownership.
- Facilitator privileges.

## 11.3 Anonymous Feedback

Anonymous feedback should hide the author's identity from other participants.

The system may retain an internal participant relationship to support:

- Editing the author's own feedback.
- Preventing duplicate votes.
- Managing reactions.
- Enforcing session permissions.

Do not expose internal participant IDs or user IDs in anonymous feedback responses.

## 11.4 Invitation Links

Use cryptographically random invitation tokens.

Store a hash of the token where practical.

Invitation links should be revocable or expire according to the session's configuration.

Do not rely on an unguessable retrospective UUID as the only authorization mechanism.

## 11.5 Data Integrity

Implement database constraints for:

- Unique workspace membership.
- Unique participant votes per feedback item.
- Unique reactions per participant and reaction type.
- Valid feedback categories.
- Valid retrospective states.
- Referential integrity.

---

# 12. Subscription Plans

Implement a basic plan abstraction without payment processing.

Initial plans:

## Free

- One workspace.
- One team.
- Up to eight members.
- Up to eight participants per retrospective.
- Unlimited retrospective sessions.
- Basic retrospective templates.
- Thirty-day history.
- Markdown export.

## Pro

- Multiple teams.
- Unlimited members.
- Unlimited history.
- All export formats.
- Advanced templates when available.

Implement plan restrictions through a centralized plan/usage service backed by the `PlanLimits` configuration table.

Do not scatter hardcoded plan checks across controllers.

Manually upgrade selected beta customers.

Payment processing can be introduced after validating willingness to pay.

---

# 13. Testing Requirements

Prioritize tests around business rules, authorization and real-time consistency.

## 13.1 Unit Tests

Cover:

- Retrospective lifecycle transitions.
- Feedback creation and modification.
- Anonymous feedback behavior.
- Grouping and moving feedback.
- Voting limits.
- Reaction uniqueness.
- Action item management.
- Summary aggregation.
- Subscription limits.

## 13.2 Integration Tests

Cover:

- Google authentication flow configuration.
- Workspace isolation.
- Team authorization.
- Retrospective creation.
- Feedback submission.
- Vote and reaction persistence.
- Summary generation.
- Markdown and CSV export.
- Completed-session restrictions.

## 13.3 Real-Time Tests

Verify:

- Participants receive newly created feedback.
- Feedback updates reach other participants.
- Group changes are broadcast.
- Votes and reactions update correctly.
- Participants cannot receive events from unrelated retrospectives.
- Reconnecting participants can restore the latest board state.

---

# 14. Deployment and Operations

The first release should use minimal infrastructure.

Required:

- One ASP.NET Core application instance.
- Managed PostgreSQL.
- HTTPS.
- Environment-based configuration.
- Database migrations.
- Structured application logging.
- Basic health endpoint.
- Automated backups through the database provider.

Avoid:

- Kubernetes.
- Redis.
- RabbitMQ.
- Distributed caches.
- Dedicated worker services.
- Separate frontend hosting unless necessary.

Use a simple CI/CD pipeline for building, testing and deploying the application.

---

# 15. Implementation Milestones

The objective is to deliver a usable beta over one development weekend.

Estimated effort: approximately 20–25 focused development hours, assuming heavy use of AI coding assistance.

## Milestone 1 — Foundation

- Create solution structure.
- Configure PostgreSQL and EF Core.
- Implement user authentication.
- Implement workspace and membership.
- Implement team creation.
- Deploy the application.

**Acceptance criteria:** A user can authenticate, access a workspace and create a team.

## Milestone 2 — Retrospective Management

- Create retrospective sessions.
- Implement session lifecycle.
- Implement invitation links.
- Implement participant registration.
- Implement board loading.

**Acceptance criteria:** A facilitator can create a session and invite participants.

## Milestone 3 — Collaborative Board

- Implement feedback creation.
- Implement editing and deletion.
- Implement anonymous feedback.
- Implement SignalR.
- Implement grouping.
- Implement voting.
- Implement reactions.

**Acceptance criteria:** Multiple participants can collaborate on the same board and see changes without refreshing the page.

## Milestone 4 — Facilitation and Summary

- Implement facilitator controls.
- Implement action items.
- Implement summary aggregation.
- Implement Markdown export.
- Implement CSV export.
- Implement print-friendly summary.

**Acceptance criteria:** A facilitator can complete a session, generate a summary and export the results.

## Milestone 5 — Release Preparation

- Implement plan restrictions.
- Validate authorization.
- Add basic error handling.
- Test the complete user journey.
- Verify deployment.
- Invite initial beta teams.

**Acceptance criteria:** A team can complete a retrospective without developer assistance.

---

# 16. MVP Definition of Done

The MVP is considered ready when all the following are true:

- [ ] Users can authenticate using Google.
- [ ] Users can create and manage a workspace.
- [ ] Users can create teams.
- [ ] Facilitators can create retrospective sessions.
- [ ] Participants can join using invitation links.
- [ ] Participants can submit anonymous feedback.
- [ ] Feedback updates are delivered in real time.
- [ ] Participants can edit and delete their own feedback.
- [ ] Participants can group related feedback.
- [ ] Participants can vote on feedback.
- [ ] Participants can react to feedback.
- [ ] Facilitators can control the retrospective lifecycle.
- [ ] Facilitators can create and assign action items.
- [ ] Completed sessions become read-only.
- [ ] Structured summaries can be generated.
- [ ] Summaries can be exported to Markdown.
- [ ] Feedback and action items can be exported to CSV.
- [ ] Workspace and retrospective authorization are enforced.
- [ ] The application is deployed and accessible over HTTPS.
- [ ] At least two participants can complete a retrospective simultaneously.

---

# 17. Development Instructions for AI Coding Agents

The implementation should follow these principles throughout development.

1. Prioritize a working end-to-end user journey over architectural perfection.
2. Keep the application as a modular monolith.
3. Avoid unnecessary abstractions and generic frameworks.
4. Keep business logic in application/domain services, not controllers or SignalR hubs.
5. Use Entity Framework Core migrations.
6. Enforce authorization on the server, never just in the frontend.
7. Persist mutations before broadcasting SignalR events.
8. Use the database as the source of truth.
9. Keep frontend dependencies minimal.
10. Write tests for important business rules and security boundaries.
11. Do not introduce infrastructure without a demonstrated requirement.
12. Complete one milestone before starting unrelated features.
13. Run the build and relevant tests after each significant change.
14. Keep configuration externalized through environment variables.
15. Document any deliberate simplifications made for the MVP.

**Most importantly:** Do not attempt to implement the entire specification in one generation request. Work milestone by milestone, verify each implementation and maintain a working application throughout development.

---

# 18. Post-MVP Roadmap

After the first release, prioritize based on user feedback.

Potential additions:

- AI-generated retrospective summaries.
- Historical trend analysis.
- Recurring issues detection.
- Custom retrospective templates.
- Jira and Linear integrations.
- Slack and Microsoft Teams integrations.
- Automated action-item follow-ups.
- Organization-level reporting.
- Stripe subscriptions.
- Multiple application instances and SignalR backplane.

The first commercial validation objective should be to recruit 5–10 teams, observe repeat usage and establish whether teams are willing to pay for the product.

**MVP success is not measured by feature count. It is measured by whether teams repeatedly use the product to conduct and document their retrospectives.**

---

# 19. Account Closure

- Authenticated users can close their account from the Account page.
- Closing an account signs the user out, prevents future sign-ins, and invalidates existing tokens.
- Owned workspaces and retrospective data are retained for a configurable retention window (`AccountRetention:ClosedAccountRetentionDays`, default 90 days) and automatically purged by the retention worker afterwards.
- Users can request immediate deletion by emailing the configured `Support:Email` address.
- Remaining participation in other workspaces is anonymized when the retention worker purges the account.
- Closure state is stored on the user record as `ClosedAt`; authentication is rejected for closed accounts.
- Unit and integration tests cover closure, blocked sign-in, invalidated tokens, and retention cleanup.

# 20. Data Privacy Policy

- [x] Draft an initial Data Privacy Policy at `docs/legal/privacy-policy-draft.md` covering EU, US, and all other continental regions.
- Draft covers GDPR requirements for EU users, US state privacy laws (including CCPA/CPRA), UK GDPR, Canada PIPEDA, Brazil LGPD, Australia’s Privacy Act, and other regional frameworks.
- Draft documents data categories, lawful bases, retention and deletion (including configurable closed-account retention and automatic purge), processors, international transfers, security, cookies, children’s privacy, and user rights.
- [ ] Complete all bracketed legal/entity/subprocessor/address placeholders.
- [ ] Obtain legal review for target launch markets.
- [ ] Publish the policy at a stable URL and link it from the sign-in and account pages.

# 21. Team-Scoped Membership, Notifications, and Summary Sharing

- Adding a workspace member requires selecting one or more teams or **All teams**; all-teams access automatically covers teams created later.
- `WorkspaceMember.TeamAccessScope` (`AllTeams` / `SelectedTeams`) plus `TeamMembers` rows persist assignment; workspace owners/admins always have all-team access.
- Team lists, team retrieval, team history, retrospective access, and joining enforce team access; invitation participants retain their session access, and facilitators retain access to their own sessions.
- Pro workspaces can send team-specific email notifications when a retrospective moves from Draft to Collecting, excluding the facilitator and closed accounts. Notifications are written to a generic transactional `OutboxMessages` table in the same transaction as the status change or share update and dispatched asynchronously by `OutboxWorker` with bounded concurrency, retries, and exponential backoff.
- Pro workspaces can share a completed retrospective summary with all teams or selected teams. Facilitators and workspace owners/admins manage sharing; newly included team members receive an email and can read the shared summary.
- Outbox messages store a stable `MessageType` and JSON payload; handlers implement `IOutboxHandler<TMessage>` and are registered by message type, so no method delegates or method bodies are serialized. Email delivery is abstracted behind `IEmailSender`. When `Brevo:ApiKey` is configured, `BrevoEmailSender` posts to the Brevo transactional email API; otherwise `LoggingEmailSender` is used for local development. Configure `Brevo:ApiKey`, `Email:FromAddress`, `Email:FromName`, `Email:PublicBaseUrl`, and the `Outbox` section.
- Unit and integration tests cover required team selection, future-team visibility, access enforcement, Pro gating, notification recipients, and shared summary access.