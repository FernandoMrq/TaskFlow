# TaskFlow (Ballastlane challenge)

Task management API and Angular SPA: JWT auth, CRUD tasks with domain-driven status rules, Orleans grains and SQL persistence, demo data via SQL migration (`008_DemoSeed_Data.sql`).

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
| SQL Server                   | `localhost:1433` (sa / password in `docker-compose.yml`; dev-only) |


The stack runs **SQL Server** with a **healthcheck**, then the **API** (`depends_on` with `condition: service_healthy`), then the **Web** container. API and Web publish ports per the table above.

### Demo credentials (SQL migration `008_DemoSeed_Data.sql`)

Users are inserted idempotently when the API runs `SqlServerDatabaseMigrator` (same pipeline as tests). Argon2id hashes match `.tasks/users.json`.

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


All seeded **non-null** due dates are strictly after **2026-04-09**. Calendar-overdue rows are not included (that would require past due dates and would break the anchor rule); after real time advances past a task’s due date, list filters can show overdue behavior.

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

## Architecture (short)

- **TaskFlow/src/TaskManager.Domain** — aggregates, value objects, domain events, task status transitions.
- **TaskFlow/src/TaskManager.Application** — command/query handlers (register, login, task CRUD, status change).
- **TaskFlow/src/TaskManager.Infrastructure** — SQL repositories, Orleans grains/stream sync, Argon2id password hashing, JWT provider.
- **TaskFlow/src/TaskManager.Api** — ASP.NET Core hosts Orleans silo (SQL storage in non-dev), JWT bearer auth, Swagger in Development, CORS from `Cors:Origins`; demo users/tasks come from embedded SQL migrations (see `008_DemoSeed_Data.sql`).
- **TaskFlow/src/TaskManager.Web** — Angular (standalone, signals) + Angular Material; lazy-loaded tasks feature.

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

## GENAI

Interview narrative for AI-assisted delivery: [GENAI.md](./GENAI.md).

## Repository layout

- `TaskFlow/` — .NET solution, Angular app, API Dockerfile.
- `docker-compose.yml` — **root** compose file (SQL + API + Web).

