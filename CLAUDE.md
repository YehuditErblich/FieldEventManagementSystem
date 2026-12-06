# Field Event Management System

## Assignment scope
Three components: a background **Agent**, a central **Server**, and an **Angular** client.
Only one flow is implemented end to end: external source -> Agent -> Server -> SQL Server -> real-time notification to the dispatcher.
Everything else is a skeleton: interfaces and stubs, no full logic (see skill `project-conventions`).
Every architectural decision is documented with alternatives and trade-offs (see skill `documentation`).

## Stack
- Backend: .NET 10 LTS (ASP.NET Core Web API), EF Core, SQL Server
- Agent: one ASP.NET Core project (ingestion API + `BackgroundService` delivery), own SQL Server database
- Real-time: SignalR; Web Push for closed browsers (skeleton)
- Frontend: Angular 20 (standalone components, signals), plain SCSS, no UI library
- Tests: xUnit (backend), Angular default test runner (frontend)

## Solution layout
```
src/
  Contracts/FieldEvents.Contracts/   DTOs and validator of the Agent <-> Server contract. Depends only on FluentValidation.
  Shared/FieldEvents.Hosting/        Hosting helpers used by both Agent and Server: secrets file, API key hashing, ProblemDetails.
  Agent/FieldEvents.Agent/           Ingestion/, Outbox/, Delivery/, Sources/
  Server/
    FieldEvents.Domain/              entities, enums, value objects, state machine. No dependencies.
    FieldEvents.Application/         services, DTOs, validators, interfaces. Depends on Domain.
    FieldEvents.Infrastructure/      EF Core, encryption, external services. Implements Application interfaces.
    FieldEvents.Api/                 thin controllers, SignalR hub, middleware, Program.cs (composition root).
  Client/                            Angular 20 app
tests/
  FieldEvents.UnitTests/
  FieldEvents.IntegrationTests/
docs/
  architecture.md
```

## Core rules (always apply)
1. Lean, readable code: every line can be explained in a code review. No duplication, no dead code, no speculative abstractions, no commented-out code.
2. Layer dependencies point inward only: Api -> Application -> Domain; Infrastructure -> Application.
3. Controllers are thin: validate input, call one service method, map result to HTTP response. No business logic, no DbContext.
4. Secrets (connection strings, keys, passwords) never live in the repo. They are loaded from a private file outside the project. See skill `security`.
5. Sensitive data is protected at rest: passwords and API keys hashed, truly sensitive fields encrypted.
6. Async all the way for I/O; pass `CancellationToken`.
7. Tests cover business logic and critical flows; no trivial tests.
8. Every change must pass the `code-review` skill checklist.

## Working mode
- Work in small steps: one file per edit, no giant outputs, so a session never gets blocked mid-task.
- Requirements arrive in parts; implement only what the current part asks for.

## Skills
| Skill | Use for |
|---|---|
| `project-conventions` | naming, folder structure, lean code, skeleton rules |
| `backend-dotnet` | API, Application, Domain (state machine), Infrastructure code |
| `database-sqlserver` | EF Core model, migrations, queries, performance |
| `agent` | the Agent: ingestion, outbox, delivery, sources |
| `realtime` | SignalR, connection tracking, notifications, Web Push |
| `frontend-angular` | Angular 20 code |
| `styling` | SCSS design system, no UI library |
| `security` | secrets, hashing, encryption, auth, source authentication, input handling |
| `testing` | writing backend and frontend tests |
| `documentation` | architecture document, decision records, README |
| `code-review` | checklist before finishing any change |
