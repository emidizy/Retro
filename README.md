# Retro

Collaboration tool for team retrospectives. Quick, simple, effective.

Retro is a lightweight, real-time retrospective app for software teams: create a workspace and team, start a session, collect anonymous feedback, group and vote on observations, agree on action items, then generate and export a structured summary.

## Stack

- **Backend:** ASP.NET Core 10, Entity Framework Core, PostgreSQL, SignalR
- **Frontend:** Stencil web components served from the API's `wwwroot`
- **Auth:** Google Identity Services (ID token exchanged for a JWT)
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
| `Cors:AllowedOrigins` | Optional origins when running the Stencil dev server on port 3333 |

### Google sign-in

Create an OAuth 2.0 **Web** client ID in Google Cloud Console, add your app origin to Authorized JavaScript origins, and set `Authentication:Google:ClientId`. The frontend loads Google Identity Services, receives an ID token, and exchanges it at `POST /api/auth/google`. The API validates the token, creates the user and personal workspace if needed, and returns a JWT.

## Product behaviour

- **Lifecycle:** Draft → Collecting → Discussing → Completed. Only the facilitator (session creator) can change stages, lock submissions, manage invitations or create/edit action items. Completed sessions are read-only.
- **Anonymous participation:** Invitation links (`/join/{token}`, 7-day expiry, revocable, stored hashed) create a server-issued participant token. Anonymous feedback responses never include the author's user or participant id.
- **Collaboration:** SignalR group `retrospective:{id}` broadcasts feedback, groups, reactions, votes, action items, presence and status changes. REST mutations persist first, then broadcast; reconnecting clients reload the full board from the API.
- **Plans:** `Free` includes one workspace, one team, up to 8 members, up to 8 participants per retrospective, Classic template, 30-day history and Markdown export. `Pro` unlocks more teams/members, unlimited retrospective participants, all templates, unlimited history and CSV export. Limits are configured in the `PlanLimits` table and shown in the PlanView from `GET /api/plans`. Owners can switch plans from the PlanView (or `PUT /api/workspaces/{id}/plan`).
- **Session history:** Team retrospectives are returned newest-first in pages from `GET /api/teams/{teamId}/retrospectives?page=1&pageSize=10&search=&status=&from=&to=`, with title search, status filter, created-date range, and pagination controls on the team page.
- **Account closure:** Users can close their account from the Account page. Closure signs them out, blocks future sign-ins and invalidates existing tokens. Owned workspaces and retrospective data are retained for the configured `AccountRetention:ClosedAccountRetentionDays` window (default 90 days) and then automatically purged by the retention worker; users can request immediate deletion by emailing the configured `Support:Email` address.
- **Summary/export:** Deterministic summary generated from completed session data; Markdown, CSV (Pro) and print-friendly browser PDF via CSS print styles.

## API overview

- Auth: `GET /api/auth/config`, `POST /api/auth/google`, `POST /api/auth/dev`, `GET /api/me`, `POST /api/me/close`
- Workspaces: `/api/workspaces`, `/api/workspaces/{id}/members`, `/api/workspaces/{id}/plan`
- Teams: `/api/teams`, `/api/teams/{id}`
- Plans: `GET /api/plans`
- Retrospectives: `/api/teams/{teamId}/retrospectives?page=1&pageSize=10&search=&status=&from=&to=`, `/api/retrospectives/{id}`, `start`, `discuss`, `complete`, `lock`, `unlock`, `join`, `participants`, `invitation`
- Feedback/groups: `/api/retrospectives/{id}/feedback`, `/api/feedback/{id}`, `/api/feedback/{id}/move`, `/api/retrospectives/{id}/groups`, `/api/groups/{id}/feedback`
- Reactions/votes: `/api/feedback/{id}/reactions`, `/api/feedback/{id}/votes`
- Action items: `/api/retrospectives/{id}/actions`, `/api/actions/{id}`
- Summary/export: `/api/retrospectives/{id}/summary`, `/export/markdown`, `/export/csv`
- Invitations: `POST /api/invitations/{token}/join`
- SignalR: `/hubs/retrospectives`, method `JoinRetrospective(retrospectiveId)`
- Health: `GET /health`

## Deployment

The API serves the built Stencil assets from `wwwroot`, so one ASP.NET Core instance plus managed PostgreSQL is enough. Enable HTTPS at the host/proxy, set secrets through environment variables, run EF migrations during deploy, and configure Google OAuth to match the public origin. Multi-instance SignalR scaling is intentionally out of scope for the MVP.

