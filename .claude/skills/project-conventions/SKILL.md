---
name: project-conventions
description: General project conventions - naming, folder structure, code style, lean code without duplication, skeleton rules, git. Use when creating any new file, project, or feature in this repo.
---

# Project conventions

## Feature organization
- Backend: group by feature inside each layer, e.g. `Application/Events/`, `Application/Users/`.
- Frontend: group by feature, e.g. `src/app/features/events/`. Shared code in `src/app/shared/`, singletons in `src/app/core/`.

## Naming
- C#: PascalCase for types/methods/properties, `_camelCase` for private fields, `camelCase` for locals/parameters. Async methods end with `Async`. Interfaces start with `I`.
- DTOs: `CreateEventRequest`, `EventResponse` (request/response suffix).
- Angular files: kebab-case, Angular 20 style (`event-list.ts`, `event-list.html`, `events.service.ts`).
- SQL: tables plural PascalCase (`Events`), columns PascalCase, PK `Id`, FK `<Entity>Id`.

## Style
- One public type per file.
- Small methods with a single responsibility. Early returns over nested ifs.
- No magic strings/numbers - use constants, enums, or options classes.
- Comments explain *why*, not *what*. No commented-out code.
- No unused usings, imports, variables, or packages.
- Nullable reference types enabled; `TreatWarningsAsErrors` in all C# projects.
- Shared build settings in `Directory.Build.props` at repo root.
- `.editorconfig` at repo root is the source of truth for formatting.

## Lean code, no duplication
- Write only what the current requirement needs. No "for later" hooks, options, or parameters.
- Logic that appears twice moves to one place (helper, extension method, shared component).
- No abstraction with a single implementation, except at a layer boundary (an Application interface implemented in Infrastructure).
- Code must be understood in one read: clear names, no clever tricks, no deep nesting.
- Each topic is defined in one skill; other skills only point to it.

## Skeleton (parts outside the implemented flow)
- An interface with the real signature, plus a stub implementation registered in DI.
- The stub throws `NotImplementedException` with a clear message (`"Web Push delivery is a skeleton - see docs/architecture.md"`).
- No fake logic, no hardcoded return values pretending to work.
- Each skeleton is listed in `docs/architecture.md` with how it would be completed.

## Git (agile workflow)
- `main` always builds and its tests pass.
- One branch per user story: `feature/<short-name>`, `fix/<short-name>`, `docs/<short-name>`.
- One commit per completed task inside the story: small, builds on its own, code together with its tests.
- Commit messages: imperative, short subject line (`Add event registration endpoint`); body explains *why* when not obvious.
- A finished story is merged to `main` with `--no-ff`, so each story stays visible as one unit in history.
- Never commit secrets, `bin/`, `obj/`, `node_modules/`, `dist/`, `.angular/`.
