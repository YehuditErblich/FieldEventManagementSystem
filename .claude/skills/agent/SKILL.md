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
- The `BackgroundService` reads `Pending` events whose `NextAttemptAt` has passed, and sends each over HTTPS **outside any transaction**.
- Every attempt sends the same `EventId`; the Server is idempotent on it.
- Outcomes:
  - 2xx, or Server reports it already exists -> `Delivered`.
  - No response, timeout, or 5xx -> stays `Pending`, `AttemptCount++`, `NextAttemptAt` = now + exponential delay up to a cap.
  - Permanent 4xx -> `Failed` with `LastError`.
- Retry delay is one pure function (`RetryPolicy.NextDelay(attemptCount)`) - unit tested. No Polly.
- Authenticates to the Server with the Agent key from the secrets file (skill `security`).

## Adding a source
- Register the source and issue its key; store only the hash.
- If its format differs, add an `ISourceAdapter` that maps it to the shared model.
- The pipeline (outbox, delivery) never changes for a new source.
