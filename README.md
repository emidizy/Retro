# Retro

Collaboration tool for team retrospectives. Quick, simple, effective.

Retro is a lightweight, real-time retrospective app for software teams: create a workspace and team, start a session, collect anonymous feedback, group and vote on observations, agree on action items, then generate and export a structured summary.

## Stack

- **Backend:** ASP.NET Core 10, Entity Framework Core, PostgreSQL, SignalR
- **Frontend:** Stencil web components served from the API's `wwwroot`
- **Auth:** Google Identity Services (ID token exchanged for a JWT). Auth responses include the token expiry; the frontend watches expiry and handles `401` responses by redirecting to `/signin?returnTo=...` with an expiry notice, preserving the page the user was on.
- **Tests:** NUnit unit, integration and SignalR tests

## Project layout

```text
src/
  Retro.Backend/
    Retro.Domain/           Entities and enums
    Retro.Application/      Use cases, DTOs, plan rules, summary/export services
    Retro.Infrastructure/   EF Core persistence, JWT, Google token validation
    Retro.WebApi/           Controllers, SignalR hub, auth, middleware, wwwroot
  Retro.Web/                Stencil components and frontend services
tests/
  Retro.UnitTests/
  Retro.IntegrationTests/
infra/
  docker-compose.yml        Local PostgreSQL
docs/plan/mvp.md            MVP specification
```

## How to Run locally

Prerequisites: .NET 10 SDK, Node.js 20+, PostgreSQL 16+ (or Docker). Run the commands below from the repository root.

1. Start PostgreSQL (or use your own instance and update the connection string):

   ```powershell
   docker compose -f infra/docker-compose.yml up -d
   ```

2. Apply database migrations (already applied to the local `RetroDb` database if you followed the initial setup):

   ```powershell
   $env:ASPNETCORE_ENVIRONMENT = 'Development'
   dotnet ef database update --project src/Retro.Backend/Retro.Infrastructure --startup-project src/Retro.Backend/Retro.WebApi
   ```

3. Build the frontend into `Retro.WebApi/wwwroot`:

   ```powershell
   cd src/Retro.Web
   npm install
   npm run build
   cd ../..
   ```

4. Run the API (it serves the frontend at the same origin):

   ```powershell
   dotnet run --project src/Retro.Backend/Retro.WebApi --launch-profile http
   ```

   Open <http://localhost:5152>. In Development, the sign-in page offers a **Development sign-in** form so you can test without Google credentials. Set `Authentication:Google:ClientId` to enable Google sign-in.

5. Run the tests:

   ```powershell
   dotnet test tests/Retro.UnitTests/Retro.UnitTests.csproj
   dotnet test tests/Retro.IntegrationTests/Retro.IntegrationTests.csproj
   ```

## Configuration

Local non-secret defaults live in `appsettings.Development.json`. Production configuration and secrets must be supplied through environment variables or a secret store; never commit real secret values.

| Setting | Purpose |
|---|---|
| `ConnectionStrings:DefaultConnection` | PostgreSQL connection string |
| `Jwt:Issuer`, `Jwt:Audience` | Token issuer and audience validation |
| `Jwt:ExpiryHours`, `Jwt:ClockSkewMinutes` | Token lifetime and clock skew |
| `Authentication:Google:ClientId` | Google OAuth web client ID used to validate ID tokens |
| `Authentication:DevLogin:Enabled` | Development-only sign-in endpoint; keep `false` in production |
| `Metrics:ApiKey` | Shared key required in `X-Metrics-Key` header for `/metrics`; when unset, `/metrics` is enabled only in Development/Testing |
| `Support:Email` | Support email shown to users requesting immediate deletion after account closure |
| `AccountRetention:ClosedAccountRetentionDays` | Number of days closed accounts and owned data are retained before automatic purge (default `90`) |
| `Email:FromAddress` | Sender address used for team notification emails; must be a verified sender in Brevo when Brevo is enabled |
| `Email:FromName` | Sender display name used in notification emails (default `Retro`) |
| `Email:PublicBaseUrl` | Public application origin used to build links in notification emails |
| `Brevo:ApiKey` | Brevo API key for transactional email. When blank, the logging email sender is used (suitable for local development) |
| `Brevo:Endpoint` | Brevo transactional email endpoint (default `https://api.brevo.com/v3/smtp/email`) |
| `Outbox:BatchSize` | Maximum outbox messages loaded per processing batch (default `50`) |
| `Outbox:MaxAttempts` | Maximum delivery attempts before a message is marked failed (default `5`) |
| `Outbox:MaxConcurrency` | Maximum concurrent outbox handler executions per batch (default `5`) |
| `Outbox:PollIntervalSeconds` | Delay between empty outbox polls (default `5`) |
| `Outbox:RetryDelaySeconds` | Base retry delay in seconds, doubled after each failure (default `30`) |
| `Cors:AllowedOrigins` | Optional origins when running the Stencil dev server on port 3333 |

### Google sign-in

Create an OAuth 2.0 **Web** client ID in Google Cloud Console, add your app origin to Authorized JavaScript origins, and set `Authentication:Google:ClientId`. The frontend loads Google Identity Services, receives an ID token, and exchanges it at `POST /api/auth/google`. The API validates the token, creates the user and personal workspace if needed, and returns a JWT.

## Product behaviour

- **Lifecycle:** Draft → Collecting → Discussing → Completed. Only the facilitator (session creator) can change stages, lock submissions, manage invitations or create/edit action items. Completed sessions are read-only.
- **Anonymous participation:** Invitation links (`/join/{token}`, 7-day expiry, revocable, stored hashed) create a server-issued participant token. Anonymous feedback responses never include the author's user or participant id.
- **Collaboration:** SignalR group `retrospective:{id}` broadcasts feedback, groups, reactions, votes, action items, presence and status changes. REST mutations persist first, then broadcast; reconnecting clients reload the full board from the API.
- **Plans:** `Free` includes one workspace, one team, up to 8 members, up to 8 participants per retrospective, Classic template, 30-day history and Markdown export. `Pro` unlocks more teams/members, unlimited retrospective participants, all templates, unlimited history, CSV export, team email notifications and summary sharing. Limits and feature flags are configured in the `PlanLimits` table and shown in the PlanView from `GET /api/plans`. Owners can switch plans from the PlanView (or `PUT /api/workspaces/{id}/plan`).
- **Session history:** Team retrospectives are returned newest-first in pages from `GET /api/teams/{teamId}/retrospectives?page=1&pageSize=10&search=&status=&from=&to=`, with title search, status filter, created-date range, and pagination controls on the team page.
- **Team-scoped membership:** Adding a workspace member requires choosing one or more specific teams or **All teams** (which also includes teams created later). Selected teams are stored in `TeamMembers`; `WorkspaceMember.TeamAccessScope` controls whether the member can see all teams or only assigned teams. Owners/admins always have all-team access. Team lists, team pages, retrospectives and joining enforce team access; facilitators retain access to their own sessions. Existing members were backfilled as All teams.
- **Members directory & invitations:** The dashboard shows a read-only paginated member list for the selected workspace (page size 5) with a Manage members action visible only to owners/admins. Member management lives on `/workspaces/{workspaceId}/members` and includes an invite form with a team-selection dropdown, pending invitations with revoke, remove actions, server-side search by name/email, and paginated member listing (`GET /api/workspaces/{id}/members?page=1&pageSize=10&search=`). Direct member addition is disabled: admins create an invitation (`POST /api/workspaces/{id}/invitations`), share the link, and the invitee accepts at `/invite/{token}` after signing in with the invited email. Pro workspaces also send the invitation email through the outbox/Brevo; Free workspaces use copyable invite links only. Invitation tokens are hashed and expire after 7 days.
- **Team notifications (Pro):** Starting a retrospective queues email notifications for active workspace members with access to that team, excluding the facilitator and closed accounts. Messages are written to the `OutboxMessages` table in the same transaction as the status change / summary share and dispatched asynchronously by `OutboxWorker` with bounded concurrency, retries, and exponential backoff. Handlers are registered by stable message type (`IOutboxHandler<TMessage>`), so no method delegates are serialized. Email delivery uses `IEmailSender`: `BrevoEmailSender` is registered when `Brevo:ApiKey` is configured, otherwise `LoggingEmailSender` is used for local development. Set `Brevo:ApiKey`, `Email:FromAddress` (verified in Brevo), `Email:FromName`, `Email:PublicBaseUrl`, and the `Outbox` options. Brevo failures throw and are retried by the outbox worker.
- **Summary sharing (Pro):** Only the retrospective facilitator and workspace owners/admins see the summary Share icon. It opens a share dialog with All teams and specific team options; changes apply immediately without a separate save action. The Export icon opens an export dialog with Markdown, CSV, and Print / Save PDF options. Newly included team members receive a notification email and can view the read-only summary. Sharing is managed from `GET/POST /api/retrospectives/{id}/summary/share-options` and `/summary/share`.
- **Account closure:** Users can close their account from the Account page. Closure signs them out, blocks future sign-ins and invalidates existing tokens. Owned workspaces and retrospective data are retained for the configured `AccountRetention:ClosedAccountRetentionDays` window (default 90 days) and then automatically purged by the retention worker; users can request immediate deletion by emailing the configured `Support:Email` address.
- **Summary/export:** Deterministic summary generated from completed session data; Markdown, CSV (Pro) and print-friendly browser PDF via CSS print styles.

## API overview

- Auth: `GET /api/auth/config`, `POST /api/auth/google`, `POST /api/auth/dev`, `GET /api/me`, `POST /api/me/close`
- Workspaces: `/api/workspaces`, `/api/workspaces/{id}/members?page=1&pageSize=10&search=` (GET paged/searchable; POST accepts `email`, `role`, `teamAccessScope`, `teamIds`), `/api/workspaces/{id}/members/{memberId}`, `/api/workspaces/{id}/plan`
- Teams: `/api/teams`, `/api/teams/{id}`
- Plans: `GET /api/plans`
- Retrospectives: `/api/teams/{teamId}/retrospectives?page=1&pageSize=10&search=&status=&from=&to=`, `/api/retrospectives/{id}`, `start`, `discuss`, `complete`, `lock`, `unlock`, `join`, `participants`, `invitation`
- Feedback/groups: `/api/retrospectives/{id}/feedback`, `/api/feedback/{id}`, `/api/feedback/{id}/move`, `/api/retrospectives/{id}/groups`, `/api/groups/{id}/feedback`
- Reactions/votes: `/api/feedback/{id}/reactions`, `/api/feedback/{id}/votes`
- Action items: `/api/retrospectives/{id}/actions`, `/api/actions/{id}`
- Summary/export: `/api/retrospectives/{id}/summary`, `/summary/share-options`, `/summary/share`, `/export/markdown`, `/export/csv`
- Invitations: `POST /api/invitations/{token}/join`
- SignalR: `/hubs/retrospectives`, method `JoinRetrospective(retrospectiveId)`
- Health: `GET /health`

## Deployment

The API serves the built Stencil assets from `wwwroot`, so one ASP.NET Core instance plus managed PostgreSQL is enough. Enable HTTPS at the host/proxy, set secrets through environment variables, run EF migrations during deploy, and configure Google OAuth to match the public origin. Multi-instance SignalR scaling is intentionally out of scope for the MVP.

