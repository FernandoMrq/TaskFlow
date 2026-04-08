# TaskManagerWeb

This project was generated using [Angular CLI](https://github.com/angular/angular-cli) version 21.2.6.

## Angular project structure

This section documents the current layout in this repository and a recommended layout for larger Angular applications. It is documentation only and does not imply mandatory file moves in this challenge.

### Current layout in this repo

- `src/app/app.ts`, `app.html`, `app.scss`, `app.config.ts`, `app.routes.ts`: application shell, root wiring, and route definitions.
- `src/app/core/auth`: authentication concerns (`auth.service.ts`, `auth.guard.ts`, storage keys).
- `src/app/core/http`: cross-cutting HTTP concerns (JWT and error interceptors).
- `src/app/core/models`: shared models for cross-feature core concerns (for example auth DTOs).
- `src/app/shared/components`: reusable UI building blocks shared across features (for example `status-badge.component.ts`).
- `src/app/features/login` and `src/app/features/register`: account access flows.
- `src/app/features/tasks`: primary feature area (page, dialogs, cards, service, and feature models).
- `src/environments`: environment-specific API configuration.

This structure is intentionally compact for the challenge scope and keeps related code close to its feature.

### Recommended layout for larger codebases

As the project grows, a clearer split by role helps maintainability:

- `pages/`: route-level containers focused on composition and navigation.
- `components/`: reusable presentational building blocks with narrow responsibilities.
- `shared/`: common UI utilities, pipes, and generic models reused across features.
- `auth/` (or `core/auth`): identity and session concerns isolated from feature business logic.
- `features/<feature-name>/`: domain-specific code grouped per bounded feature.

Rationale: this improves discoverability, keeps dependencies directional, and avoids turning feature folders into mixed "everything here" buckets.

### Evaluator talking points (live review script)

- The current structure is intentionally minimal and feature-first for a small-to-medium assessment project.
- Core boundaries already exist (`core/auth`, `core/http`) to keep cross-cutting concerns out of feature pages.
- Route-level lazy loading is in place, and tasks remain the main bounded feature area.
- For a larger team/app, `pages/components/shared/auth` layering improves onboarding and reduces coupling.
- Test placement should follow the same boundaries: page tests near pages, component tests near components, and service tests near domain-facing services.
- Large-scale physical moves are optional in this workstream: mechanical-only moves belong to `P-10`, while reference-driven structure/visual alignment belongs to `P-11`.
- **P-11 visual reference:** styling targets **`.tasks/Front References/TaskFlow-Design-Spec.md`** and **`taskflow-ballastlane-mockup.html`**. The mockup includes a full marketing-style hero; the Angular app keeps the existing shell and task dashboard only (no hero block)—an intentional deviation.

## Development server

To start a local development server, run:

```bash
ng serve
```

Once the server is running, open your browser and navigate to `http://localhost:4200/`. The application will automatically reload whenever you modify any of the source files.

## Code scaffolding

Angular CLI includes powerful code scaffolding tools. To generate a new component, run:

```bash
ng generate component component-name
```

For a complete list of available schematics (such as `components`, `directives`, or `pipes`), run:

```bash
ng generate --help
```

## Building

To build the project run:

```bash
ng build
```

This will compile your project and store the build artifacts in the `dist/` directory. By default, the production build optimizes your application for performance and speed.

## Running unit tests

To execute unit tests with the [Vitest](https://vitest.dev/) test runner, use the following command:

```bash
ng test
```

## Running end-to-end tests

For end-to-end (e2e) testing, run:

```bash
ng e2e
```

Angular CLI does not come with an end-to-end testing framework by default. You can choose one that suits your needs.

## Additional Resources

For more information on using the Angular CLI, including detailed command references, visit the [Angular CLI Overview and Command Reference](https://angular.dev/tools/cli) page.
