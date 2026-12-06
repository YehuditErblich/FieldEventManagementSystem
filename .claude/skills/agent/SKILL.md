---
name: agent
description: Rules for the FieldEvents.Agent - event ingestion from external sources, durable outbox in SQL Server, background delivery to the Server with retries, source registration and adapters. Use for any change under src/Agent or to the Agent <-> Server contract.
---

# Agent

One ASP.NET Core project (`src/Agent/FieldEvents.Agent`): an ingestion API and a `BackgroundService` that delivers to the Server. The contract DTOs live in `src/Contracts/FieldEvents.Contracts` and are shared with the Server - never redefined.

## Folders
| Folder | Responsibility |
|---|---|
| `Ingestion/` | `POST /api/events` endpoint, source API key check, request validation |
| `Outbox/` | `AgentDbContext`, `OutboxEvents` table, deduplication, status updates |
| `Delivery/` | `BackgroundService` and the typed `HttpClient` to the Server |
| `Sources/` | Source registration and `ISourceAdapter` implementations |

## Ingestion flow
1. Authenticate the source by its `X-Api-Key` header (hashed SHA-256, compared with `CryptographicOperations.FixedTimeEquals`).
2. Validate the body (includes `SourceEventId`).
3. Save to `OutboxEvents`. Only after the save, return `202 Accepted` with the `EventId`.
   - Same `SourceId` + `SourceEventId` with the same payload: return the existing `EventId`.
   - Same `SourceId` + `SourceEventId` with a different payload: return `409 Conflict`.

## OutboxEvents table (database `FieldEventsAgent`)
- `EventId` (GUID, PK)
- `SourceId`, `SourceEventId` - UNIQUE index on the pair
- `Payload`, `ReceivedAt`
- `Status`: `Pending`, `Delivered`, `Failed`
- `AttemptCount`, `NextAttemptAt`, `LastError`
- Index on (`Status`, `NextAttemptAt`) for the delivery query.

## Delivery
- Delivery is immediate: after the outbox save, ingestion calls `DeliverySignal.Notify()` and the `BackgroundService` wakes at once. The poll interval only paces retries and picks up events left from before a restart.
- Each cycle reads `Pending` events whose `NextAttemptAt` has passed, and sends each over HTTPS **outside any transaction**.
- Every attempt sends the same `EventId`; the Server is idempotent on it.
- Outcomes:
  - 2xx, or Server reports it already exists -> `Delivered`.
  - No response, timeout, or 5xx -> stays `Pending`, `AttemptCount++`, `NextAttemptAt` = now + exponential delay up to a cap.
  - Permanent 4xx -> `Failed` with `LastError`.
- Retry delay is one pure function (`RetryPolicy.NextDelay(attemptCount)`) - unit tested. No Polly.
- Authenticates to the Server with the Agent key from the secrets file (skill `security`).

## Adding a source
Three levels, choose the lowest that works:
| Source format | What is needed |
|---|---|
| Already the Agent format | Registration only |
| Different field names or structure | Registration with a field mapping (e.g. `Title` <- `$.alarm.name`), no code |
| Real conversion (XML, unit or value conversion, special date format) | An `ISourceAdapter` in code |

- Registration issues the source key; only its hash is stored.
- Mapping is applied at ingestion, **before** the outbox save: an unmappable event gets `400` at once, the outbox holds only the shared format, and a mapping change never affects events already waiting.
- Mapping is declarative only - one JSON path per target field, no expressions, no executable code. Anything beyond that is an adapter.
- The pipeline (outbox, delivery) never changes for a new source.
- Scope: the implemented flow uses a direct-format source. Field mapping and adapters are **skeleton** (registration model with mapping fields, interfaces, stubs, documented).
