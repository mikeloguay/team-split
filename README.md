# Team Split

Web application that splits a list of team players into two balanced teams based on skill level.

- **Frontend:** https://teamsplit.onrender.com
- **API docs:** https://teamsplit-api.onrender.com/scalar

## Tech stack

| Layer | Technology |
|---|---|
| Backend | ASP.NET Core 10 Minimal API |
| Database | PostgreSQL + EF Core (Npgsql) |
| Auth | Google OAuth 2.0 (JWT) |
| Frontend | React 19 + TypeScript + Vite |

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js LTS](https://nodejs.org/)
- A PostgreSQL instance
- A Google OAuth 2.0 client ID ([Google Cloud Console](https://console.cloud.google.com/))

## Environment variables

**Backend:** `DATABASE_URL`, `GOOGLE_CLIENT_ID`, `AUTH_SECRET`

`AUTH_SECRET` signs the 30-day session tokens (any long random string). When it is unset the API starts with a random key and logs a warning, so sessions end on every restart — always set it in production.

**Frontend:** `VITE_GOOGLE_CLIENT_ID` — create `frontend/.env.local`:
```
VITE_GOOGLE_CLIENT_ID=your-client-id.apps.googleusercontent.com
```

### Google Cloud Console setup

The OAuth 2.0 client ID must be a **Web application** client with these **Authorized JavaScript origins**:
- `https://teamsplit.onrender.com`
- `http://localhost:7070` (local development)

On the OAuth consent screen, publishing status must be **In production** (not "Testing"):
in Testing mode Google limits refresh/session lifetime and expires test-user grants after
7 days, which forces accounts to re-consent. No extra scopes or refresh tokens are
needed — the app only requests the ID token (`openid`, `email`, `profile`) and exchanges it
for a 30-day API token signed with `AUTH_SECRET`.

### Session persistence

Signing in exchanges the Google ID token for a 30-day API token stored in
`localStorage` (`teamsplit.token`); reloads and later visits reuse it without contacting
Google. A non-sensitive cookie (`teamsplit.email_hint`, 30 days) remembers the account
email so Google Sign-In / One Tap can preselect (`login_hint`) and auto-select
(`auto_select`) the returning user when the API token eventually expires. Explicit
logout clears the token and hint and disables One Tap until the next page load. Note
that Google itself can end its browser session (e.g. after ~14 days or when the user
signs out of Google), so one Google sign-in every few weeks may still be required.

## Running locally

```bash
# Full local stack (Aspire: API + Vite + PostgreSQL 18 with demo data)
aspire run

# Or run the pieces separately:
# Optional PostgreSQL 18 with demo data (15 players, 5 matches)
docker compose up -d db

# Backend — starts on http://localhost:8080
dotnet run --project backend/TeamSplit.Api/TeamSplit.Api.csproj

# Frontend — starts on http://localhost:7070
cd frontend && npm install && npm run dev
```

Both `aspire run` (via `WithInitFiles` in `backend/team-split.AppHost/AppHost.cs`) and
`docker compose up -d db` mount `scripts/init-test-data.sql`, which seeds a synthetic
user (`seed-test-user`) with 15 players and 5 matches and records the EF migrations so
startup does not recreate the schema. PostgreSQL only runs init scripts when its data
volume is created fresh, so delete the existing container/volume first if you want to
re-seed from scratch (e.g. `podman rm -af && podman volume ls -q | xargs -r podman volume rm -f`).
It can also be applied to an existing database with
`psql "$DATABASE_URL" -f scripts/init-test-data.sql`. In the seed data, the last three
matches give Miguel three consecutive wins and Pablo three consecutive losses without
having been used for level calculation yet, so entering or updating the last result
applies `+5` to Miguel and `-5` to Pablo.

## Automatic level adjustments

Entering or updating a match result recalculates player levels from finished matches:
3 consecutive wins add `+5`, 3 consecutive losses subtract `-5`, and draws reset streaks.
Matches are ordered chronologically; only matches not yet flagged
`UsedForLevelCalculation` are considered, and only the 3 matches that complete a streak
are flagged so leftovers can contribute to later streaks. Fewer than 3 finished matches
do nothing.

The **Partidos** screen shows this flag in the **Niveles** column as an editable
checkbox (`Usado` / `Sin usar`), saved via `PUT /matches/{id}/level-usage` with
`{usedForLevelCalculation: bool}`. Toggling it only changes the flag — it never modifies
player levels immediately. Marking a match as used excludes it from future streak
calculations; marking it as unused makes it eligible again the next time any match
result is saved.

To make affected players easy to spot, the base `Level` set by the user is never
overwritten: automatic deltas accumulate in `LevelAdjust` (positive, negative, or 0 for
unaffected players), and `EffectiveLevel = Level + LevelAdjust` is what the splitter and
UI use. `GET /players` returns `level` (effective), `baseLevel`, and `levelAdjust` for
each player; the «Mis jugadores» and selection screens show a `+5` / `-5` chip whenever
`levelAdjust != 0`. Editing a player's level updates the effective level while keeping
the accumulated adjustment.

## Other commands

```bash
dotnet build backend
dotnet test backend

cd frontend
npm run build
npm run preview
```
