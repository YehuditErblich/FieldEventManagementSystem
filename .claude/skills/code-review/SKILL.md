---
name: code-review
description: Code-review checklist to run on every change before finishing - architecture, cleanliness, security, performance, tests. Use before declaring any task done or before a commit/PR.
---

# Code review checklist

Go through every item for the changed code. Fix issues before finishing.

## Architecture
- [ ] Code is in the correct layer; dependencies point inward only.
- [ ] Controllers are thin - no business logic, no DbContext, no try/catch.
- [ ] Entities never exposed through the API - DTOs only.

## Cleanliness
- [ ] No dead code, commented-out code, unused usings/imports/packages, or TODOs left behind.
- [ ] No duplication - shared logic extracted once, no premature abstractions.
- [ ] Clear names; methods small and single-purpose.
- [ ] Builds with zero warnings; linters pass.
- [ ] Every line can be explained in a code review; nothing clever or unexplained.
- [ ] Skeleton parts follow `project-conventions` (interface + stub that throws, no fake logic).

## Styling
- [ ] No UI library added; component `.scss` holds only layout unique to it.
- [ ] No colors or sizes hardcoded in components - tokens only; no style redefined that already exists globally.

## Documentation
- [ ] Every new architectural decision is recorded in `docs/architecture.md` with alternatives and trade-offs (skill `documentation`).

## Security
- [ ] No secrets in the repo (check appsettings, environment files, tests).
- [ ] Sensitive data encrypted; passwords hashed.
- [ ] Endpoints authorized correctly; ownership checked.
- [ ] Input validated; no raw SQL concatenation; no unsafe HTML binding.
- [ ] Nothing sensitive in logs or error responses.

## Performance
- [ ] Async I/O with `CancellationToken`; no blocking calls.
- [ ] Read queries use `AsNoTracking` + projection; lists paginated; no N+1.
- [ ] Needed indexes added in migrations.
- [ ] Angular: `OnPush`, `track` in `@for`, lazy-loaded routes.

## Tests
- [ ] Business logic changes covered by focused tests; all tests pass.
