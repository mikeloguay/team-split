# AGENTS.md

This file provides guidance to agents working with code in this repository.

## Project Overview

**Team Split** is a web application that splits a list of players into two balanced teams based on skill levels.

- **Live Frontend:** https://teamsplit.onrender.com
- **Live API:** https://teamsplit-api.onrender.com

## Tech Stack

| Layer | Technology |
|---|---|
| Backend | .NET 10, ASP.NET Core Minimal API |
| Database | PostgreSQL + EF Core (Npgsql) |
| Auth | Google OAuth 2.0 + 30-day API session tokens |
| Frontend | React 19 + TypeScript + Vite |

## Commands

### Backend

```bash
dotnet build backend                                              # Build solution
dotnet run --project backend/TeamSplit.Api/TeamSplit.Api.csproj  # Run API on port 8080
dotnet test backend                                               # Run all tests
dotnet test backend --filter "FullyQualifiedName~ClassName"       # Run a single test class
```

### Frontend

```bash
cd frontend
npm install          # Install dependencies
npm run dev          # Start dev server on http://localhost:7070
npm run build        # Build for production
npm run preview      # Preview production build
```

## Architecture

### Backend (`backend/`)

Three projects in the solution:

- **`TeamSplit`** — Core library. Contains domain models (`Player`, `Team`, `Versus`), `SplitOutcome`, and the `TeamSplitter` algorithm. No external dependencies.
- **`TeamSplit.Api`** — ASP.NET Core Minimal API backed by PostgreSQL/EF Core. Exposes endpoints, persists players and matches, and depends on the core library.
- **`TeamSplit.Test`** — xUnit tests for the algorithm.

### Algorithm (`backend/TeamSplit/TeamSplitter.cs`)

1. Builds a graph where two players are connected when they share an exclusion label (they must be in different teams), and splits it into connected components.
2. Each component contributes its possible assignments to the two teams (size, level sum, and how many exclusion rules it breaks) and a knapsack DP combines them.
3. Picks the splits that break the fewest exclusion rules, then the smallest `LevelDiff`, then returns one at random (`Split`) or all of them (`TopSplits`).
4. When no split can honour every label (e.g. three players share a label), it returns the best effort and reports the affected labels via `SplitOutcome.ViolatedLabels`.

### Database migrations (`backend/TeamSplit.Api/Migrations`)

Schema is managed with EF Core migrations (`db.Database.MigrateAsync()` on startup). Databases created before migrations existed (via `EnsureCreated`) are baselined automatically by `DatabaseInitializer`.

```bash
dotnet ef migrations add <Name> --project backend/TeamSplit.Api --startup-project backend/TeamSplit.Api
```

### API Endpoints (`backend/TeamSplit.Api/Program.cs`)

| Method | Path | Description |
|--------|------|-------------|
| `POST` | `/auth/google` | Exchanges a Google ID token for a 30-day API session token |
| `GET` | `/players` | Lists the authenticated user's players (`name`, `level`, `labels`) |
| `GET` | `/players/{name}` | Returns one player |
| `POST` | `/players` | Accepts `{name, level, labels}` and creates a player |
| `PUT` | `/players/{name}` | Accepts `{level, labels}` and updates a player |
| `DELETE` | `/players/{name}` | Deletes a player |
| `POST` | `/players/split` | Accepts `{players: string[], date?: "yyyy-MM-dd"}`, returns `{matchId, team1, team2, violatedLabels}` and automatically saves the match with both goal counts `null` |
| `GET` | `/matches` | Lists the authenticated user's matches (newest first): `{id, date, team1, team2, team1Goals, team2Goals, usedForLevelCalculation}` |
| `PUT` | `/matches/{id}/result` | Accepts `{team1Goals: int? \| null, team2Goals: int? \| null}` (both ≥ 0, both set or both null) and updates the result |
| `PUT` | `/matches/{id}/date` | Accepts `{date: "yyyy-MM-dd"}` and updates the match date (can be edited from the Partidos screen) |
| `PUT` | `/matches/{id}/level-usage` | Accepts `{usedForLevelCalculation: bool}` and manually sets the flag without changing player levels (used matches are skipped by future level adjustments; unused ones become eligible again on the next result save) |
| `DELETE` | `/matches/{id}` | Deletes one of the authenticated user's matches |
| `GET` | `/scalar` | Scalar API docs UI |

All endpoints except `/auth/google` require the API's session token (`Authorization: Bearer …`). The session token is obtained by posting a Google ID token to `/auth/google`; it lasts 30 days. Errors are normalized to RFC 7807 `ProblemDetails` via a global exception handler. An odd player count throws `ArgumentException` → 400. Unknown player names in a split request are ignored.

### Authentication

Google Sign-In returns a short-lived (≈1 h) Google ID token. The frontend immediately posts it to `/auth/google`, which verifies it and returns an API-signed token valid for 30 days. That token is stored in `localStorage` (`teamsplit.token`) and sent as a bearer token, so reloads and later visits reuse the session; a `401` clears it and shows the login screen.

### Frontend (`frontend/`)

React SPA using TypeScript. Player selection state is persisted in `localStorage`.

Key files:
- `frontend/src/App.tsx` — Root component and navigation (Home, Mis jugadores, Partidos)
- `frontend/src/api.ts` — API client (includes `fetchWithRetry` for Render cold starts)
- `frontend/src/components/Players.tsx` — Player management UI
- `frontend/src/components/Splitter.tsx` — Player selection, WhatsApp list import and team display
- `frontend/src/components/Matches.tsx` — Matches table and inline result editing
- `frontend/src/whatsappList.ts` — Parses numbered WhatsApp lists (entries 1–10) and fuzzy-matches names to players (unit tests in `frontend/tests/`, run with `npm test`)

### Player Data

Players are stored in PostgreSQL (`PlayerEntity`, scoped to the Google `sub` claim) and are fully managed through the UI/API. Each player has a `Name`, a numeric `Level` and a list of exclusion `Labels`.

**Exclusion labels:** if two players share a label (e.g. `goalkeeper`), the splitter keeps them in different teams. A player can have several labels. When a label is shared by more than two players it can no longer be satisfied; the API still returns the best-effort split plus `violatedLabels` so the UI can warn.

### Match Data

Matches are stored in PostgreSQL (`MatchEntity`, scoped to the Google `sub` claim) with a `Date` (`DateOnly`), the two participating teams as `text[]`, and separate nullable integer columns `Team1Goals` / `Team2Goals`. Calling `POST /players/split` always inserts a match dated today (or the optional `date` sent by the frontend, in the user's local timezone) with both goal counts `null`. The **Partidos** screen lists them newest first and distinguishes the first result entry («Introducir resultado» / «Guardar», boxes initialized to `0`) from later edits («Editar resultado» / «Actualizar», boxes prefilled with the saved goals). Goals use numeric inputs validated as integers ≥ 0 in both client and server; clearing both resets to pending, and matches can be deleted with confirmation.

## Environment Variables

**Backend:** `DATABASE_URL`, `GOOGLE_CLIENT_ID`, `AUTH_SECRET`

`AUTH_SECRET` signs the 30-day session tokens (any long random string). When it is unset the API starts with a random key and logs a warning, so sessions end on every restart — always set it in production.

**Frontend:** `VITE_GOOGLE_CLIENT_ID` — create `frontend/.env.local`:
```
VITE_GOOGLE_CLIENT_ID=your-client-id.apps.googleusercontent.com
```

## CORS

Allowed origins: `https://teamsplit.onrender.com`, `http://localhost:7070`, `http://localhost:5500`.

## CI/CD

GitHub Actions (`.github/workflows/ci-backend.yml`) runs on push to `main` when backend files change: restore → build (Release) → test.

## Docker

`docker-compose.yml` provides a PostgreSQL 18 instance on port 5432 with credentials `teamsplit/teamsplit`.

## Conventions

- Backend uses Minimal API pattern (no controllers).
- Services like `ITeamSplitter` are registered as `Scoped`.
- Frontend uses `@react-oauth/google` for Google authentication.
- API tooling: Bruno collections in `bruno/` directory.
