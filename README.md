# TaskFlow (Ballastlane challenge)

Task management API and Angular SPA: JWT auth, CRUD tasks with domain-driven status rules, Orleans grains and SQL persistence, demo data via SQL migration (`008_DemoSeed_Data.sql`).

## GenAI documentation

**[GENAI.md](./GENAI.md)** — Long-form notes on how generative AI was used in this delivery (prompts, validation, and what was accepted or rejected). Part 2 below lists only verified, narrow uses for evaluators.

## Angular structure notes

Canonical Angular layout notes for this workstream slice are in **[`TaskFlow/src/TaskManager.Web/README.md`](./TaskFlow/src/TaskManager.Web/README.md#angular-project-structure)**, including:
- current folder-to-role mapping in this repository,
- recommended `pages/components/shared/auth` organization for larger apps,
- evaluator talking points and the scope boundary between optional `P-10` and prioritized `P-11`.

---

## Primary evaluation path: Docker Compose

From the **repository root** (this folder):

```bash
docker compose up --build
```

Wait until SQL is healthy and the API has started. Then:

| Service                      | URL                                                                |
| ---------------------------- | ------------------------------------------------------------------ |
| Web (Angular)                | [http://localhost:4200](http://localhost:4200)                     |
| API (Swagger in Development) | [http://localhost:5278/swagger](http://localhost:5278/swagger)     |
| SQL Server                   | `localhost:1433` — **`sa` / `TaskFlow@2026!`** (see `docker-compose.yml`; dev-only) |

The stack runs **SQL Server** with a **healthcheck**, then the **API** (`depends_on` with `condition: service_healthy`), then the **Web** container. API and Web publish ports per the table above.

### Demo credentials (SQL migration `008_DemoSeed_Data.sql`)

Users are inserted idempotently when the API runs `SqlServerDatabaseMigrator` (same pipeline as tests). Argon2id hashes in the migration match [`.tasks/users.json`](./.tasks/users.json) (companion reference).

**Login (SPA or Swagger “Authorize”)**

| Email                     | Password     |
| ------------------------- | ------------ |
| `demo@taskflow.local`     | `Demo#2026!` |
| `reviewer@taskflow.local` | `Demo#2026!` |

**Ids and seeded data**

| Email                     | User id (fixed)                        | Seeded tasks                 |
| ------------------------- | -------------------------------------- | ---------------------------- |
| `demo@taskflow.local`     | `1ad4232f-68f2-42c9-a04a-7c3755e1e69f` | 21 (Todo / In progress / Done) |
| `reviewer@taskflow.local` | `45874c56-7c03-4c33-bc35-d87af4f59661` | 21 (Todo / In progress / Done) |

All seeded **non-null** due dates are strictly after **2026-04-09** (see **Risks and when to apply**). Calendar-overdue rows are not included in the seed (that would require past due dates and would break the anchor rule); after real time advances past a task’s due date, list filters can show overdue behavior.

## Manual run (without Docker for the app)

1. **SQL Server** — start your instance or run only the `sql` service from Compose. Connection string format matches `TaskFlow/src/TaskManager.Api/appsettings.json` (use `127.0.0.1` on Windows hosts when connecting from the host to Docker SQL; `Encrypt=True;TrustServerCertificate=True`).
2. **API** — from `TaskFlow/`:

   ```bash
   dotnet run --project src/TaskManager.Api/TaskManager.Api.csproj
   ```

   Default dev URL is shown in console (see `Program.cs` / launch settings).
3. **Web** — from `TaskFlow/src/TaskManager.Web/`:

   ```bash
   npm ci
   npm start
   ```

   Development environment points the SPA at `http://127.0.0.1:5278` (see `environment.development.ts`).

## Tests

From `TaskFlow/`:

```bash
dotnet test
```

All test projects should pass with **zero build warnings** (`dotnet build`).

## Architecture

### System diagram

```mermaid
flowchart TB
  subgraph client [Browser]
    SPA[Angular SPA]
  end
  subgraph host [ASP.NET Core host + Orleans silo]
    API[TaskManager.Api]
    JWT[JWT Bearer auth]
    APP[Application layer handlers]
    G[Orleans TaskGrain]
    EVT[Domain events → SQL log + Orleans streams]
  end
  DB[(SQL Server — app schema + Orleans clustering / persistence)]
  SPA -->|HTTPS REST + CORS| API
  API --> JWT
  JWT --> APP
  APP --> DB
  APP --> G
  APP --> EVT
  G --> DB
  EVT --> DB
```

### Layered solution

- **TaskFlow/src/TaskManager.Domain** — aggregates, value objects, domain events, task status transitions.
- **TaskFlow/src/TaskManager.Application** — command/query handlers (register, login, task CRUD, status change).
- **TaskFlow/src/TaskManager.Infrastructure** — SQL repositories, Orleans grains and stream-backed domain dispatch, Argon2id password hashing, JWT provider.
- **TaskFlow/src/TaskManager.Api** — ASP.NET Core hosts Orleans silo (SQL storage in non-dev), JWT bearer auth, Swagger in Development, CORS from `Cors:Origins`; demo users/tasks come from embedded SQL migrations (see `008_DemoSeed_Data.sql`).
- **TaskFlow/src/TaskManager.Web** — Angular (standalone, signals) + Angular Material; lazy-loaded tasks feature.

### Architectural decisions and trade-offs

- **Dual-write (SQL + grain):** The `tasks` table is the queryable source of truth for lists; after each successful commit, `ITaskGrainSync` projects the row into `TaskGrain` state so per-task concurrency and fast activation stay in Orleans without dropping relational reporting. Trade-off: two persistence legs to keep consistent (ordering: SQL first, then grain sync and events).
- **Domain events → composite dispatcher:** Events go to an SQL-backed event log and Orleans streams for cross-cutting subscribers. Trade-off: more moving parts than a single bus; chosen to satisfy both durability and silo-local consumers.
- **JWT for SPA:** Bearer tokens issued at login/register; Angular stores and sends them on API calls. Trade-off: stateless validation vs server sessions—appropriate for this API surface.
- **Orleans in-process with API:** Simplifies local and Docker deployment; clustering uses SQL membership scripts. Trade-off: silo lifecycle tied to the API process unless scaled out explicitly.
- **Explicit CORS origins:** Configured per environment (Compose sets `localhost` / `127.0.0.1` for the SPA). Wildcard + credentials patterns were avoided.

## Public HTTP API (SDD §2.4)

Base URL: `http(s)://<host>:<port>` (Compose maps API to **5278** on the host).

**Unauthenticated**

| Method | Path                  | Description                                 |
| ------ | --------------------- | ------------------------------------------- |
| GET    | `/api/public/status`  | Health payload for load balancers / compose |
| GET    | `/api/public/version` | API version string                          |
| POST   | `/api/auth/register`  | Register; returns JWT + user info           |
| POST   | `/api/auth/login`     | Login; returns JWT + user info              |

**Authenticated** — `Authorization: Bearer <JWT>`

| Method | Path                     | Description                                                           |
| ------ | ------------------------ | --------------------------------------------------------------------- |
| POST   | `/api/tasks`             | Create task                                                           |
| GET    | `/api/tasks`             | List tasks (query: `status`, `page`, `pageSize`, `sortBy`, `sortDir`) |
| GET    | `/api/tasks/{id}`        | Get task by id                                                        |
| PUT    | `/api/tasks/{id}`        | Update task                                                           |
| PATCH  | `/api/tasks/{id}/status` | Change status (`NewStatus` body)                                      |
| DELETE | `/api/tasks/{id}`        | Soft-delete task                                                      |

Task mutations may send header `X-Timezone-Offset-Minutes` (JavaScript `Date.getTimezoneOffset()`) for due-date calendar rules.

In Development, `GET /` redirects to Swagger.

## Definition of Done (SDD §6) — smoke checklist

Use this after `docker compose up` or local API + web:

- Register a new user; log in; session persists across refresh (JWT in storage).
- Create, list (with filter/pagination), edit, change status, and delete tasks; errors show sanely.
- Demo login shows seeded tasks (Todo / In progress / Done); overdue appears naturally once wall-clock passes a task’s future due date.
- `GET /api/public/status` returns 200.
- `dotnet test` green; `npm run build` succeeds for the SPA.

## Part 2 — AI integration and GenAI workflow

This section documents **only** verified uses of generative AI in this workstream. It does **not** imply RAG, embeddings, or autonomous tooling. Evaluators can cross-check scope here; narrative detail and critique live in **[GENAI.md](./GENAI.md)** (expanded further in slice P-08).

1. **Separate task SDD:** AI was used to help generate a distinct task-level SDD (workstream material under `.tasks/`), not to replace human review of requirements.
2. **Commit messages and naming:** AI assisted with wording for commit messages and branch or slice naming where useful.
3. **Code review for patterns:** AI was used to recheck adherence to chosen project patterns (layers, auth, Orleans usage) before merge-style checkpoints.
4. **Repeated-code problem:** Where similar handlers or wiring duplicated structure, AI helped propose consistent patterns (always verified with tests and review).
5. **Date validation (past vs “today”):** AI helped reason through calendar and timezone-offset rules for due dates versus the evaluation “today,” aligned with domain rules and headers.
6. **Demo seed data:** AI helped shape bulk seed SQL and related data from **author-defined** demo users (fixed ids and `[Demo]` task titles in `008_DemoSeed_Data.sql`), not arbitrary production-like personas.

Further reflection, sample prompts, and validation notes: **[GENAI.md](./GENAI.md)**.

## Risks and when to apply

- **A.9 anchor (demo due dates):** Seeded tasks with **non-null** `due_date` are all **after 2026-04-09**. If you change the seed or the evaluation clock, re-check list filters and overdue behavior; do not add “forced overdue” rows without reconciling domain rules and the anchor comment in `008_DemoSeed_Data.sql`.

## Future improvements

- Broader Orleans deployment (multi-silo, dashboards) beyond the single-process Docker demo.
- Additional automated E2E coverage for auth and task flows.
- Optional read-model projection if list query patterns outgrow direct SQL.

## Repository layout

- `TaskFlow/` — .NET solution, Angular app, API Dockerfile.
- `docker-compose.yml` — **root** compose file (SQL + API + Web).
