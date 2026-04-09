# TaskFlow — Frontend Product Specification

This document describes the Angular SPA behavior, UX rules, state, and how the UI aligns with the TaskFlow HTTP API. It is written for product, UX, and frontend engineers.

**Runbooks:** Docker Compose, service URLs, demo credentials, and local dev commands are in the repository root [`README.md`](./README.md).

---

## 1. Product overview

The web client is a single-page application that lets users register, sign in, and manage a personal task list: create and edit tasks in dialogs, filter by status, paginate, change status along allowed transitions, and soft-delete tasks. Authentication is JWT-based with local persistence across reloads.

---

## 2. User stories

### 2.1 Core (informal)

**As a** visitor,  
**I want to** register or log in from dedicated pages,  
**So that** I can reach my tasks and stay signed in after refresh.

**As a** signed-in user,  
**I want to** see my tasks on a main list with loading feedback,  
**So that** I understand what is on my plate.

**As a** signed-in user,  
**I want to** filter by status and move through pages,  
**So that** I can focus on relevant work.

**As a** signed-in user,  
**I want to** create and edit tasks with title, optional description, and optional due date,  
**So that** I capture work items with enough context.

**As a** signed-in user,  
**I want to** change status only through allowed steps and see when something is overdue,  
**So that** the UI matches the real lifecycle rules.

**As a** signed-in user,  
**I want** clear error feedback when the API rejects input or my session ends,  
**So that** I can correct course without silent failure.

**INVEST notes (optional):** Routing separates auth pages from the guarded task hub. Dialogs keep list and forms modular. Status change is its own flow from the card actions.

---

## 3. UX and interaction rules

### 3.1 Navigation and access

| Rule | Behavior |
|------|----------|
| Default route | Root path redirects to the task hub. |
| Unknown routes | Redirect to the task hub. |
| Task hub | Requires authentication; unauthenticated visitors are redirected to login. |
| After login/register | Navigate to the task hub on success. |
| Logout | Clears stored credentials and navigates to login. |

### 3.2 Session and tokens

- JWT and a minimal user profile object are stored in **browser local storage** after login or register.
- On application start, the client attempts to hydrate session state from storage; corrupt or partial data clears the session.
- An HTTP interceptor attaches `Authorization: Bearer <token>` to all requests **except** login and register URLs.
- On **401** from protected APIs, the client clears the session, navigates to login, and shows a session-expired style message. Login/register 401 shows an inline-friendly error (problem `detail` when present, otherwise a generic invalid-credentials message).

### 3.3 Task list page

- Loads the first page on init and after actions that change data (create, edit, delete, status change).
- **Status filter:** Dropdown (including an “all” empty value). Changing filter resets to the first page.
- **Pagination:** Uses server-driven page index and page size; if the current page is empty but total count implies a lower last page, the client adjusts the page index and reloads.
- **Loading:** Loading state with skeleton placeholders for cards.
- **Empty states:** Handled implicitly via an empty card list (no special copy required by this spec).

### 3.4 Task cards

- Show title, status badge, formatted due date when present, and action buttons.
- **Done** tasks: **Edit** and **Delete** are disabled (cannot mutate completed work in the UI, matching API rules).
- **Change status** is shown only when the domain allows at least one next status from the current one.
- **Overdue presentation:** The card uses a local calendar comparison (local midnight) for highlighting overdue when status is not Done and a due date exists. This can occasionally differ from the server `isOverdue` flag, which uses UTC calendar rules—both are acceptable product signals but may not always match on the same calendar day near zone boundaries.

### 3.5 Create / edit dialog

- **Create:** Empty form with title (required), optional multiline description, optional due date (native date input).
- **Edit:** Loads full task via `GET` by id before open (ensures description and timestamps are current), then patches the form. Uses the same submit path conceptually as create with PUT for updates.
- **Due date encoding:** The date input is converted to an ISO string using a fixed midday local time anchor before send, so the calendar day selected is stable when serialized.
- **Optional due date:** An empty or cleared due date should result in omitting `dueDate` or sending `null` on create/update; the server then performs **no** “past date” validation for that field (validation applies only when a non-null due date is sent).
- **Client validation:** Title required; title max length in the form is **500** characters (wider than the server’s **200**-character domain limit—users may hit a **400/422** response if they exceed server rules).
- Success closes the dialog and shows a short success snackbar; failures rely on the global error interceptor (snackbar with problem detail when available).

### 3.6 Delete flow

- Confirmation dialog with the task title; on confirm, calls delete API, shows success snackbar, refreshes list.

### 3.7 Change-status flow

- Dialog shows allowed next statuses derived from the same transition table as the backend (Todo → InProgress; InProgress → Todo or Done; Done → none).
- On confirm, calls `PATCH` with `newStatus`. **No** timezone offset header is sent on this call (only create/update send it).

### 3.8 Error feedback

- For **400**, **409**, **422**: snackbar with API Problem Details `detail` when present.
- Generic network errors fall through without a specialized message in some paths (list/edit errors may be no-ops in subscribe handlers—known UX gap).

---

## 4. Alignment with backend behavior

Detailed **backend product rules, security choices, and architecture** are documented in the root [`BACKEND_SPEC.md`](./BACKEND_SPEC.md). This specification describes SPA behavior and **HTTP/API alignment** only; it does not restate backend implementation or infrastructure narratives.

| Topic | Frontend behavior | Backend expectation |
|-------|-------------------|---------------------|
| Auth | Bearer token on protected routes | JWT on task routes |
| User identity | Not sent in task bodies | Owner from `sub` claim |
| Create default status | Not user-selected | Server defaults to Todo |
| Status strings | `Todo`, `InProgress`, `Done` | Exact PascalCase match |
| Due date past | Not explicitly blocked in the form | **Rejected on create/update** only when a **non-null** due date is sent; **must not be in the past** relative to client calendar when `X-Timezone-Offset-Minutes` is sent on POST/PUT. Omitted or `null` `dueDate` skips past-date validation. |
| Timezone header | Sent on POST and PUT tasks only | Optional; JS `getTimezoneOffset()` |
| List query | `page`, `pageSize`, optional `status` | Defaults page 1, size 20; optional sort params exist on client models but primary UI may omit them |
| Delete | HTTP DELETE | Soft delete; 204 |
| Done immutability | Buttons hidden/disabled | 422 on update/delete |

---

## 5. State and data flow

- **Global auth state:** Signals for token and user; computed `isAuthenticated` and `currentUser`.
- **Task list state:** Signals for items, total count, page index, page size, status filter, loading.
- **Dialogs:** Imperative `MatDialog` open/close; boolean `afterClosed` drives refresh.
- **HTTP:** RxJS observables with `finalize` for loading flags; no global NgRx store in the current scope.

---

## 6. Technical stack (frontend)

- Angular (standalone components, signals for key state).
- Angular Material (toolbar, cards, buttons, form fields, dialogs, paginator, snack bars).
- Lazy-loaded routes for login, register, and tasks page.
- Development API base URL points to loopback host and the API dev port configured for local runs.

---

## 7. Validation rules (mandatory product rule)

**Due date cannot be in the past** from the product perspective—**only when a due date is present**:

- **Absent or null:** If the user leaves due date empty or clears it, the request omits or nulls `dueDate`; the server does **not** run “past vs today” validation for that field.
- The **authoritative** enforcement is on the **server** on create and full update **when a non-null due date is sent**: a due date on a calendar day before “today” is rejected, with “today” aligned to the browser’s calendar when `X-Timezone-Offset-Minutes` is sent.
- The **client** should prefer picking today or future dates in the date input when a date is chosen; a future enhancement could add a synchronous date validator matching server rules. Until then, users may submit a past calendar date and receive an error snackbar from the API.

**Acceptance criteria**

- **Scenario**  
  **Given** the user opens create or edit and leaves due date empty (or clears it)  
  **When** they submit with a valid title  
  **Then** the mutation succeeds without a “due date in the past” error attributable to the absent due date  

- **Scenario**  
  **Given** the user opens create or edit and selects a due date before today in the local calendar  
  **When** they submit  
  **Then** the API rejects the mutation and the UI shows the error detail in a snackbar (and does not claim success)  

- **Scenario**  
  **Given** the user selects today or a future date  
  **When** they submit a create or update within title length accepted by the server  
  **Then** the mutation succeeds and the list refreshes  

---

## 8. Non-functional expectations

- **Responsive / mobile-first:** Layout uses constrained dialog widths and full-width-friendly cards (`min(100vw - padding, max-width)` patterns).
- **Accessibility:** Material components provide baseline roles/labels; forms use labeled fields. Further audits (contrast, focus traps) are incremental improvements.
- **Security:** Tokens in local storage (XSS risk surface—standard trade-off for this demo; not a refresh-token design).
- **Build:** Production build must succeed; unit tests exist at least at smoke level for the shell app.

---

## 9. Demo usage (behavioral)

- Reviewers can sign in with seeded demo accounts; **email, password, and fixed user ids** are listed in the root [`README.md`](./README.md) (Demo credentials / Ids and seeded data).
- Because seeded due dates are future-relative at seed design time, overdue styling may not appear until real dates pass; that is expected.

---

## 10. Definition of done (frontend)

- [ ] Register, login, logout, and guarded routing work end-to-end against the API.
- [ ] Task CRUD, status changes, filter, and pagination reflect server totals and items.
- [ ] Due date and Done immutability rules are reflected in UI affordances and server errors are surfaced.
- [ ] JWT attached to task calls; timezone header on create/update matches backend contract.
- [ ] No unhandled console errors in happy-path demos (stretch goal for all error paths).

---

## 11. Known gaps / intentional exclusions

- No client-side mirror validation for the 200-character title server limit (form allows 500).
- No offline mode or optimistic concurrency display.
- No explicit sort controls in the main spec’d flow (API supports sort query params if added later).
- No refresh token or silent renew.
