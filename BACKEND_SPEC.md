# TaskFlow — Backend Product Specification

This document describes the backend product behavior, rules, and quality expectations for the TaskFlow task-management API and its supporting infrastructure, as implemented in the repository. It is written for product, QA, and backend engineers.

**Runbooks:** Docker Compose, service URLs, demo credentials, and local dev commands are in the repository root [`README.md`](./README.md).

---

## 1. Product overview

TaskFlow is a small full-stack task manager: users register and sign in, then create, list, view, update, change status, and soft-delete **their own** tasks. The HTTP API is an ASP.NET Core application that co-hosts an Orleans silo, persists domain data in SQL Server, and issues JWT bearer tokens for authenticated clients.

**Primary outcomes**

- Isolated multi-tenant behavior by user: one user cannot read or mutate another user’s tasks (enforced as “not found” for cross-tenant access).
- Predictable task lifecycle with explicit status rules and immutability once work is completed.
- Operational visibility via public health and version endpoints.

---

## 2. User stories

### 2.1 Core (informal)

**As a** new visitor,  
**I want to** register with email, password, and display name,  
**So that** I receive a token and can use the task API without manual provisioning.

**As a** returning user,  
**I want to** log in with email and password,  
**So that** I get a JWT and my session works with subsequent API calls.

**As an** authenticated user,  
**I want to** create tasks with optional description and due date,  
**So that** I can track work with a default starting status.

**As an** authenticated user,  
**I want to** list my tasks with optional status filter, paging, and sorting,  
**So that** I can find and prioritize work at scale.

**As an** authenticated user,  
**I want to** open, edit, and delete my tasks and move them through Todo → In progress → Done (with limited reopen),  
**So that** the app matches how I manage real work.

**INVEST notes (optional):** Stories are sized for vertical slices (auth vs task CRUD vs list query options). Status change is a distinct capability from field updates. Public endpoints are intentionally thin.

---

## 3. Business and technical rules

### 3.1 Authentication and identity

| Rule | Description |
|------|-------------|
| Identity source | The authenticated user id is taken **only** from the JWT `sub` claim (string GUID). It is never accepted from the request body for authorization. |
| Token format | JWT bearer, HS256, symmetric key from configuration (issuer, audience, signing key, expiry minutes). |
| Claims | `sub` (user id), email, name, plus a framework-compatible name identifier aligned with the user id. Inbound claim mapping is disabled so `sub` remains available for lookups. |
| Registration | Email must match a simple pattern (non-empty local and domain parts with a dot in the domain); stored normalized to lowercase. Name is required (non-whitespace). Password is hashed (Argon2id in infrastructure); **raw password is never returned**. |
| Duplicate email | Registration fails with a conflict outcome when the email already exists. |
| Login | Invalid email format, unknown user, or wrong password all yield the same unauthorized outcome (no user enumeration via distinct messages). |
| Anonymous access | `POST /api/auth/register`, `POST /api/auth/login`, and public routes under `/api/public/*` do not require a token. |

- **Cryptography (passwords):** **Argon2id** is used because it is among the leading memory-hard password hashing algorithms in common use (OWASP-aligned modern practice) and to demonstrate deliberate selection of strong defaults over legacy schemes.

### 3.2 Task ownership and isolation

| Rule | Description |
|------|-------------|
| Ownership | Every task has exactly one `userId` (owner). On create, owner is the authenticated user. |
| Read/update/delete/status | If the task id does not exist **or** exists but belongs to another user, the API responds as **not found** (same shape for both cases). |
| Listing | Only non-deleted tasks for the authenticated user are returned; optional filter by status. |

### 3.3 Task fields and validation

| Field | Rule |
|-------|------|
| Title | Required; non-empty after trim; maximum **200** characters. |
| Description | Optional; if provided, maximum **2000** characters after trim rules in domain. |
| Status on create | Not supplied by client on create; domain defaults new tasks to **Todo**. |
| Status values | Closed set with exact string labels: `Todo`, `InProgress`, `Done` (PascalCase). Unknown values are rejected. |
| Due date | Optional. **Past-date validation runs only when a due date value is present** (non-null on create or full update): the calendar due date must not be before the client’s “today” (see section 3.4). If the client omits `dueDate` or sends `null`, **no** due-date validation runs for that field. Persisted tasks may still have past due dates (overdue); loading from storage does not re-validate “past” for reads. |
| Completed tasks | Tasks in **Done** cannot be updated (field changes) or deleted. Status change from Done is not allowed. |

### 3.4 Due date and calendar “today” (mandatory product rule)

**Due date cannot be in the past** for **new input** on **create** and **update** (replace semantics on update for the due date path)—**only when a due date is supplied**.

- **Absent or null:** If `dueDate` is omitted from the JSON body or explicitly `null`, the server does **not** apply the “not in the past” rule to that field; optional-field semantics apply (no validation error solely for “missing” due date).
- The server compares the **calendar date** of the due value (in UTC after normalization) to a **“today”** derived either from **UTC** or from the caller’s local calendar.
- Callers that are browser-based should send the optional HTTP header `X-Timezone-Offset-Minutes` with the value of JavaScript `Date.getTimezoneOffset()` on **create** and **update** so “today” matches the user’s local calendar.
- If the header is missing, invalid, or outside a tolerated integer range (implementation allows roughly ±840 minutes with slack), **today** defaults to the **UTC calendar date**.
- If the header is present but not a valid integer, it is ignored (null effective offset).
- **Reconstitution path:** When loading existing rows, past due dates are allowed so overdue tasks remain valid entities.

**Overdue flag (server):** A task is considered overdue when it has a due date, the due date’s calendar day is before **today in UTC** (domain helper), status is not Done, and the task is not deleted. This can differ slightly from a browser-only “local midnight” overdue check on the same ISO timestamp.

### 3.5 Status state machine

Allowed transitions:

- **Todo** → **InProgress** only (cannot skip straight to Done).
- **InProgress** → **Done** or **Todo** (reopen).
- **Done** → *(none)* terminal.

Invalid transitions produce a domain rule violation with a clear message (e.g. cannot transition from X to Y).

### 3.6 Deletion semantics

- Deletes are **soft**: rows are marked deleted in the database; routine queries exclude deleted rows.
- After delete, domain events dispatch and Orleans grain state is synchronized to reflect removal (tombstone behavior in grain).

### 3.7 Layering and implementation constraints

| Rule | Description |
|------|-------------|
| Clean architecture | Domain has no dependency on EF, Dapper, Orleans, or ASP.NET types. Application orchestrates use cases. Infrastructure implements persistence, hashing, JWT, Orleans, and SQL migrations. |
| Data access | **Microsoft.Data.SqlClient** with parameterized SQL. **No Entity Framework, no Dapper.** |
| Orchestration | **No Mediator library**; handlers are explicit DI types. |
| API style | Classic MVC controllers (not minimal endpoints for this codebase’s stated convention). |
| Dual-write | Relational `tasks` table is the queryable source of truth for lists; after successful commit, grain projection and domain-event dispatch run (SQL event log and Orleans streams). Ordering: persist task row, then dispatch events, then grain sync. |
| Dual-write failure | SQL and Orleans grain storage are **not** one atomic transaction. If grain projection fails after the row and event log append succeed, the API returns **500** (after bounded retries with backoff in `TaskGrainSync`); the committed SQL row remains authoritative for list/detail reads until projection succeeds on a retry or manual reconciliation. Operators should monitor logs for repeated projection failures. |
| Orleans | Co-hosted in-process with the API; clustering uses SQL in non-development profiles and localhost clustering in development/testing; streams use memory transport in development with note that production would typically use durable providers. |
| CORS | Explicit allowed origins from configuration (fallback to local dev SPA origin if unset). Credentials-oriented wildcard patterns are avoided. |
| Errors | RFC 7807 Problem Details with titles mapped from error class; unhandled exceptions caught by middleware return 500 with safe detail outside development/testing. JWT challenge returns Problem Details for 401. |

### 3.8 Architecture and technology choices

| Choice | Rationale |
|--------|-----------|
| **Microsoft Orleans** | Adopted in part to demonstrate solid familiarity with the framework and **distributed actor-style domain modeling** in .NET—not only CRUD over HTTP. **Domain changes dispatch through Orleans** as well as the relational path: after SQL commit, **grain projection** and **domain-event publication** use Orleans streams (and related grain patterns) in line with the dual-write ordering in §3.7—showing **event-driven projection** and subscriber-style concerns, not only grains as passive state bags. |
| **Orleans 10** | Pinned to this major line to avoid serialization and messaging pitfalls involving **`CancellationToken`** and related types that affected older Orleans versions; the version choice keeps grain calls and serializer behavior predictable for this codebase. |

### 3.9 Public endpoints

| Endpoint | Behavior |
|----------|----------|
| `GET /api/public/status` | 200 with a healthy status string and parseable timestamp. |
| `GET /api/public/version` | 200 with a semantic version string (e.g. 1.0.0). |

Development hosts may redirect the site root to Swagger UI.

---

## 4. HTTP API surface (contract-oriented notes)

Base path pattern: `/api/...`. JSON uses typical ASP.NET Core camelCase property names unless configured otherwise.

### 4.1 Auth (no bearer required)

- `POST /api/auth/register` — Body: email, password, name. Success: 201 + token payload. Validation failures: 400. Duplicate email: 409.
- `POST /api/auth/login` — Body: email, password. Success: 200 + token payload. Failure: 401.

Response body includes token, userId, email, name (no password).

### 4.2 Tasks (bearer required)

Header: `Authorization: Bearer <JWT>`.

Optional on **POST** and **PUT** only: `X-Timezone-Offset-Minutes: <int>` (JS `getTimezoneOffset()`).

- `POST /api/tasks` — Create. Body: title (required), description (optional), dueDate (optional, ISO). Success: 201 + task body and Location route to get-by-id.
- `GET /api/tasks` — List. Query: `status` (optional), `page` (default 1), `pageSize` (default 20), `sortBy`, `sortDir`. Sort fields allowlisted: `createdAt`, `updatedAt`, `dueDate`, `title`, `status`. Sort direction: `asc` or `desc` (case-insensitive). Invalid filter or sort → 400.
- `GET /api/tasks/{id}` — Detail for owned task; otherwise 404.
- `PUT /api/tasks/{id}` — Full update of title, description, due date; 404 if not owned/missing; 422 if Done or domain validation fails.
- `PATCH /api/tasks/{id}/status` — Body: `newStatus` string. 422 on bad status or illegal transition.
- `DELETE /api/tasks/{id}` — Soft delete; 204; 422 if Done.

### 4.3 Task response shape (conceptual)

Task detail includes: id, title, description, status, dueDate (nullable), userId, isOverdue, createdAt, updatedAt.

List summary includes: id, title, status, dueDate (nullable), isOverdue.

Paged list wrapper includes: items, totalCount, page, pageSize, hasNextPage, hasPreviousPage.

### 4.4 HTTP status semantics (summary)

| Condition | Typical status |
|-----------|----------------|
| Success create | 201 |
| Success update / status / get | 200 |
| Success delete | 204 |
| Validation / bad query | 400 |
| Missing auth | 401 |
| Not found / wrong owner | 404 |
| Duplicate email | 409 |
| Domain rule (due date past, Done immutability, bad transition, etc.) | 422 |
| Unhandled server error | 500 |

---

## 5. Non-functional requirements

- **Security:** No secrets in source; configuration-driven JWT key; parameterized SQL only; CORS explicitly configured.
- **Reliability:** Database migrations run on startup outside the dedicated test host environment; SQL Server health gating is used in containerized stacks.
- **Observability:** Problem responses include trace correlation where implemented; public status endpoint for load balancers.
- **Quality bar:** Automated tests span domain, application, infrastructure, and API integration; builds target zero warnings in the solution’s standard CI expectations.
- **Portability:** Docker Compose can run SQL Server, API, and web client together for demos; local dev URLs are pinned in development settings.

---

## 6. Demo and seed data (behavioral)

- Database migrations apply idempotent demo users and tasks in non-test environments so reviewers can log in immediately after bringing the stack up.
- **Concrete logins and ids:** see the root [`README.md`](./README.md) (Demo credentials / Ids and seeded data).
- Two demo accounts share the same documented demo password; each receives a multi-status task set (Todo, In progress, Done) for list and filter demos.
- Seeded tasks that carry a non-null due date are chosen so initial evaluation runs do not violate the **due date not in the past** rule for create/update; overdue behavior appears naturally once wall-clock time passes a future due date.

---

## 7. Acceptance criteria (BDD-style)

### 7.1 Due date validation

- **Scenario (omit or null due date — no past-date check)**  
  **Given** an authenticated user  
  **When** they create or fully update a task without a `dueDate` property or with `dueDate` null  
  **Then** the API does not return a “due date cannot be in the past” outcome for that field (other validation may still apply)  

- **Scenario (reject past due on create)**  
  **Given** an authenticated user whose local calendar date is D (with optional timezone offset header matching the client)  
  **When** they create a task with a due date on calendar day before D  
  **Then** the API responds with an unprocessable entity outcome and a message stating that the due date cannot be in the past  

- **Scenario (allow today or future)**  
  **Given** the same user and header behavior  
  **When** they create a task with due date on D or later  
  **Then** the task is created and returned with a generated id  

- **Scenario (persisted overdue still readable)**  
  **Given** a task stored with a due date in the past and status not Done  
  **When** the owner fetches the task or lists tasks  
  **Then** the task is returned and may show `isOverdue` true per server rules  

### 7.2 Ownership

- **Scenario**  
  **Given** two distinct registered users each with tasks  
  **When** user A lists tasks  
  **Then** only user A’s tasks appear  

- **Scenario**  
  **Given** a task owned by user A  
  **When** user B requests get, update, delete, or status change by that task id  
  **Then** the API responds as not found and does not mutate the task  

### 7.3 Status and immutability

- **Scenario**  
  **Given** a Todo task owned by the caller  
  **When** they patch status to InProgress  
  **Then** the task returns with status InProgress  

- **Scenario**  
  **Given** a Todo task  
  **When** they patch status directly to Done  
  **Then** the API rejects the transition  

- **Scenario**  
  **Given** a Done task  
  **When** they attempt update or delete  
  **Then** the API rejects the operation with a domain rule outcome  

### 7.4 Authentication

- **Scenario**  
  **Given** valid registration fields and a fresh email  
  **When** the client registers  
  **Then** the response contains a JWT and no password field  

- **Scenario**  
  **Given** wrong password for an existing user  
  **When** the client logs in  
  **Then** the response is unauthorized  

---

## 8. Definition of done (backend)

- [ ] Rules in section 3 are covered by automated tests or explicit integration checks where appropriate.
- [ ] API behavior matches status and error mapping in section 4.
- [ ] Due date policy in section 3.4 is documented to QA and enforced on create/update paths.
- [ ] No use of banned persistence stacks (EF, Dapper) or Mediator library in the solution scope.
- [ ] Soft delete and list filtering remain consistent after mutations.
- [ ] Public status and version endpoints succeed in deployed environments.

---

## 9. Intentional exclusions

- No password-strength policy encoded beyond hashing and non-empty hash path (product may add constraints later).
- No refresh tokens or server-side session store (stateless JWT only).
- No cross-user task sharing or roles.
- No minimal-API surface for task routes in the current architecture choice.
