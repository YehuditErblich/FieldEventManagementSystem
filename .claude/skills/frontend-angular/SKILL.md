---
name: frontend-angular
description: Rules for Angular 20 code - standalone components, signals, new control flow, services, HTTP, forms, routing. Use for any change under src/Client.
---

# Angular 20

## Structure
```
src/app/
  core/       interceptors, guards, auth, global services (singletons)
  shared/     reusable presentational components, pipes, directives
  features/   one folder per feature, lazy-loaded routes
```

## Components
- Standalone only (no NgModules). `ChangeDetectionStrategy.OnPush` always.
- `inject()` instead of constructor injection.
- Signals for state: `signal`, `computed`, `input()`, `output()`, `model()`. Avoid manual subscriptions.
- Built-in control flow: `@if`, `@for` (with `track`), `@switch`. No `*ngIf` / `*ngFor`.
- Separate `.html` / `.scss` files unless the template is tiny.
- Smart (feature/page) vs presentational (shared) components - presentational ones get data only via inputs.
- No business logic in templates; no function calls in templates other than signals.

## Data & HTTP
- One API service per feature, `providedIn: 'root'`, typed with interfaces matching backend DTOs.
- Base API URL from `environment` files - never hardcoded.
- Prefer `httpResource` / `toSignal` for reads; `HttpClient` observables for writes.
- Functional interceptors: auth token, global error handling.
- Functional guards (`CanActivateFn`) for route protection.

## Forms
- Reactive typed forms (`FormBuilder.nonNullable`). Validation messages shown consistently via a shared component.

## Routing
- Lazy load every feature with `loadComponent` / `loadChildren`.

## Security
- Never use `bypassSecurityTrust*` or `innerHTML` with unsanitized data.
- Store no secrets in the client. Tokens handled per skill `security`.

## Styling
- No UI libraries (Angular Material, Bootstrap, Tailwind, PrimeNG, etc.). All styling follows skill `styling`.
- Real-time updates come from the single realtime service - see skill `realtime`.

## Style
- Strict TypeScript (`strict: true`), no `any`.
- ESLint (`angular-eslint`) + Prettier must pass.
