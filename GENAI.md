# GENAI narrative (EPIC-07 / US-04, TASK-07.1)

This document describes how generative AI was used in the TaskFlow challenge: what we asked for, what we accepted, what we rejected, and how we validated results.

## Prompt (representative)

We used the AI assistant to accelerate **implementation** against an existing SDD: align the .NET + Orleans + SQL backend with REST contracts, add an Angular Material SPA for auth and task CRUD, wire JWT and CORS, add Docker Compose for SQL + API + Web, and produce delivery docs (README, endpoints list, demo seed users).

Constraints we stated explicitly:

- No secrets in source; dev-only defaults in compose and appsettings.
- Password hashing via Argon2id; task rules and status transitions stay in the domain layer.
- Idempotent demo seed: re-runs must not duplicate users or seed tasks (detected by fixed demo emails and `[DemoSeed]` titles).
- Frontend must avoid console errors in normal flows; loading and empty states should be usable on small viewports.

## Sample output (what we kept)

- **Scaffolding** for Angular standalone components, Material layout, and HTTP interceptors for JWT.
- **Dockerfile** patterns for the API (multi-stage `dotnet publish`) and the SPA (Node build + nginx static hosting).
- **Compose** ordering: SQL `healthcheck` and `depends_on: condition: service_healthy` before the API container starts (TASK-08.1).
- **Documentation structure** for README (run paths, tests, architecture summary, public endpoints).

## Critical analysis

- **Trust but verify:** Generated code for Orleans streams, SQL migrations, and auth must be checked against the SDD and run under `dotnet test` and manual smoke. AI is strong at boilerplate and weak at subtle distributed-systems edge cases (membership rows, stream subscription lifetime) without a failing test.
- **Domain vs shortcuts:** Creating an “overdue” demo task purely through HTTP handlers is blocked by the domain rule that due dates cannot be in the past on create/update. The codebase documents the chosen compromise: handlers create the task, then a **narrow SQL patch** adjusts `due_date` for the demo row, followed by `ITaskGrainSync` to refresh Orleans state. That is intentional and called out in code comments—not a silent hack.
- **Security posture:** AI-suggested CORS `*` or wildcard credentials were rejected; origins are explicit in configuration.
- **UI polish:** Skeleton loaders and empty-state CTAs improve perceived quality but do not replace functional tests for auth and CRUD.

## Edge cases the model tended to miss

- **Calendar vs UTC:** Due dates use client timezone offset headers for “today”; seeds and tests must be explicit about UTC vs local date boundaries.
- **Compose networking:** Browser calls `localhost` on the host, not the Docker service name—documented API URL for the SPA build must match published ports.
- **Idempotent seeds:** Without unique natural keys (email, fixed titles), re-entrant seeds duplicate data.
- **Orleans dev clustering:** Local development uses localhost clustering to avoid stale ADO.NET membership during rapid restarts; container vs host differences need the right `ASPNETCORE_ENVIRONMENT` and connection strings.

## Validation approach

1. **Automated:** `dotnet test` for domain, application, API, and infrastructure test projects; `npm run build` for the Angular app (production configuration).
2. **Compose:** `docker compose up` from the repository root; wait for SQL healthy, then API on port **5278**, Web on **4200**.
3. **Manual smoke (SDD §6 style):**
   - Register a new user and log in.
   - Create, edit, delete, and change status of tasks; confirm validation and pagination.
   - Log in as demo user and confirm seeded tasks show Todo, In progress, Done, and one overdue row.
   - Hit `GET /api/public/status` and OpenAPI `/swagger` in development.

This file is linked from the root [README.md](./README.md).
