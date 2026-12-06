---
name: documentation
description: Documentation rules - architecture document structure, decision record template with alternatives and trade-offs, README with run instructions and AI-usage section, Mermaid diagrams. Use when writing docs/architecture.md, README.md, or after any architectural decision.
---

# Documentation

## docs/architecture.md - sections (follow the assignment's submission order)
1. System diagram (Mermaid)
2. Components: Agent, Server, Angular - responsibility of each
3. The Agent: ingestion, outbox, delivery, retries, adding a source
4. Event state machine: states, transitions diagram, history
5. ERD (Mermaid `erDiagram`)
6. Security: authentication, authorization, source authentication, encryption per channel, data at rest
7. Availability and failure handling: what happens when each component is down
8. Trade-offs and known limitations
9. Bonus: offline support

## Decision template (every decision uses it)
```markdown
### <Decision title>
- **Decision:** what was chosen.
- **Alternatives considered:** each option, one line.
- **Why:** the reason this option fits the requirements.
- **Trade-offs:** what we give up, and when the decision should be revisited.
```

## Decisions to record (from the architecture phase)
| Topic | Decision | Rejected alternatives |
|---|---|---|
| Agent implementation | One ASP.NET Core project: ingestion API + `BackgroundService` delivery | Python FastAPI (extra language); separate API and Worker processes (more setup, justified only if ingestion must survive a delivery crash) |
| Source -> Agent | `POST /api/events` over HTTPS, per-source API key header, `SourceEventId` in body | - |
| Agent -> Server | HTTPS POST with durable outbox, retries, idempotent Server | RabbitMQ (extra infrastructure); gRPC (extra contract, no gain for small events); WebSocket (open connection does not guarantee delivery); in-memory Channel (events lost on crash) |
| Agent storage | SQL Server, separate database per component, same instance | SQLite (assignment specifies SQL Server). Trade-off: if the whole instance is down, the Agent cannot ingest either |
| Server -> Angular (connected) | SignalR hub `/hubs/events`, `EventCreated` to the dispatchers group | SSE (one-way, manual routing); raw WebSocket (hand-written infrastructure); polling/long polling (not immediate) |
| Notification when browser is closed | Web Push with Service Worker and VAPID; one subscription per device | SMS (cost, delay); native app push (requires an app). Explain closing a window vs fully exiting the browser |
| Connection state | In-memory SignalR connection tracking per `UserId` | Limitation: multiple servers need a backplane |
| Retries | `NextAttemptAt` column in the outbox, no Polly | Polly (in-process retries do not survive restarts) |
| Adding a source | Three levels: direct format, declarative field mapping at registration, `ISourceAdapter` in code; mapping applied before the outbox | Adapter per source only (code change for every source); mapping with expressions/scripts (security risk, hard to test) |
| Shared contract | `FieldEvents.Contracts` project | Duplicated DTOs in Agent and Server |

## README.md
- Prerequisites and run instructions for each component (Server, Agent, Client), migrations, tests.
- Secrets file: where to create it, `FIELDEVENTS_SECRETS_PATH`, link to `secrets.example.json`.
- **AI usage** section: what the AI proposed, what was checked, what was changed or rejected. Include the GPT architecture discussion and that SQLite was replaced by SQL Server after review.

## Style
- Diagrams in Mermaid inside Markdown - no image files.
- Short sentences, tables for comparisons, no repeated content between README and architecture document (link instead).
