# Architecture - Field Event Management System

Every decision below follows one template: decision, alternatives considered, why, trade-offs.
Implemented end to end: source -> Agent -> Server -> SQL Server -> real-time notification to the dispatcher. Everything else is a skeleton (interfaces and stubs).

## 1. System diagram
```mermaid
flowchart LR
    S1[Sensor / external system] -- HTTPS + source key --> A
    subgraph Agent[FieldEvents.Agent]
        A[Ingestion API] --> O[(FieldEventsAgent DB<br/>OutboxEvents)]
        O --> D[Delivery BackgroundService]
    end
    D -- HTTPS + agent key<br/>idempotent EventId --> API
    subgraph Server[FieldEvents Server]
        API[Ingestion endpoint] --> APP[Application services]
        APP --> DB[(FieldEvents DB)]
        APP --> HUB[SignalR hub]
        APP --> PUSH[Web Push sender]
    end
    HUB -- WSS + JWT --> UI[Angular client]
    PUSH -- VAPID, via the browser push service --> SW[Browser Service Worker]
```

## 2. Components
| Component | Responsibility | Does not |
|---|---|---|
| Agent | Receives events from sources, authenticates them, stores them durably, delivers them to the Server with retries | Hold business logic or the event lifecycle |
| Server | Business logic, state machine, users and permissions, persistence, notifications | Talk to external sources directly |
| Angular | Separate screens per user type, real-time updates | Enforce permissions (the Server does) |
| Contracts | The Agent <-> Server DTOs, shared by both sides | Depend on anything |

### Shared contract
- **Decision:** a small `FieldEvents.Contracts` project with the request DTO, field limits, route and header name.
- **Alternatives considered:** duplicated DTOs in the Agent and the Server; an OpenAPI-generated client.
- **Why:** one definition, compile-time safety on both sides, no code generation step.
- **Trade-offs:** the Agent and the Server must be deployed with compatible versions. Revisit (versioned routes) if they are released independently.

### Shared hosting helpers
- **Decision:** a small `FieldEvents.Hosting` project with the secrets-file loader, API key hashing and comparison, and the ProblemDetails exception handler. The contract validator lives in `FieldEvents.Contracts`.
- **Alternatives considered:** copy the code into the Agent and the Server.
- **Why:** both hosts must behave identically (same key comparison, same error format, same validation rules), so an event the Agent accepts is never rejected by the Server for its content.
- **Trade-offs:** one more project; it must stay limited to hosting concerns, never business logic.

## 3. The Agent
### Implementation
- **Decision:** one ASP.NET Core project: an ingestion API plus a `BackgroundService` that delivers.
- **Alternatives considered:**
  - Python FastAPI - a second language and toolchain to maintain, with no gain for small JSON events.
  - Node.js (Express) - same objection; the shared contract and validator could not be reused as compiled code.
  - Serverless functions (Azure Functions / AWS Lambda) - ties the Agent to a cloud provider, and it would still need a durable queue for the outbox.
  - Two .NET processes (API and Worker) - a structural variant of the chosen option; see trade-offs.
- **Why:** same language and tooling as the Server, so the contract and its validator are shared; one process is enough because the outbox decouples ingestion from delivery.
- **Trade-offs:** a crash of the process stops both ingestion and delivery. Split into two processes if ingestion must survive a delivery crash.

### Source -> Agent
- **Decision:** `POST /api/events` over HTTPS, a per-source API key in a header, and the source's own `SourceEventId` in the body.
- **Why:** HTTP is what every source can call; `SourceEventId` lets the Agent detect a source that resends.
- Same `SourceEventId` and same content returns the existing `EventId`; different content returns `409 Conflict`.

### Agent -> Server
- **Decision:** HTTPS POST from a durable outbox, with retries; the Server is idempotent on `EventId`.
- **Alternatives considered:** RabbitMQ (extra infrastructure); gRPC (extra contract, no gain for small events); WebSocket (an open connection does not guarantee delivery); in-memory channel (events lost on crash).
- **Why:** events are small and few; durability comes from the outbox, not the transport.
- **Trade-offs:** delivery is at-least-once. A new event is sent immediately (ingestion wakes the delivery worker); only retries wait for the poll interval. Revisit a broker when there are several consumers or high load.

### Agent storage
- **Decision:** SQL Server, a separate database per component (`FieldEventsAgent`, `FieldEvents`) on the same instance.
- **Alternatives considered:** SQLite (suggested by AI, rejected - the assignment specifies SQL Server).
- **Trade-offs:** if the whole SQL Server instance is down, the Agent cannot ingest either.

### Retries
- **Decision:** `Status`, `AttemptCount`, `NextAttemptAt` columns in the outbox; exponential delay up to a cap. Transient errors (timeout, 5xx) retry; permanent errors (400, 401) mark the event `Failed`.
- **Alternatives considered:** Polly.
- **Why:** retries stored in the database survive restarts; in-process retries do not.

### Manual report by a dispatcher
- **Decision:** a signed-in dispatcher can report an event through a minimal form. It calls `POST /api/events` on the Server, which builds an `IngestEventRequest` (`SourceId = "manual"`) and passes it to the same ingestion service the Agent uses.
- **Alternatives considered:** sending the form to the Agent with a source key.
- **Why:** the Agent authenticates external systems by key, and a browser cannot keep a key secret. The dispatcher is already authenticated by JWT. Reusing the ingestion service gives the same validation, storage and real-time notification without duplicated code.
- **Trade-offs:** a manual report does not pass through the outbox; if the Server is down the form shows an error and the dispatcher resends.

### Adding a source
- **Decision:** three levels - direct format (registration only), declarative field mapping at registration (`Title <- $.alarm.name`), or an `ISourceAdapter` in code. Mapping runs before the outbox save.
- **Alternatives considered:** an adapter per source (code change for every source); mapping with expressions or scripts.
- **Why:** most sources need no code; the outbox holds only the shared format; declarative mapping cannot execute code.
- **Trade-offs:** complex conversions still need code. Scope: mapping and adapters are a skeleton.
- **Implemented now:** sources are registered in the secrets file (`Sources:Registered:<id>:KeyHash`); a source without `FieldMapping` uses `DirectFormatAdapter`. The registry is read at startup, so a new source takes effect after the Agent restarts (outbox events are not lost by the restart).
- **Skeleton:** `FieldMappingAdapter` throws `NotImplementedException`. To complete it: read each JSON path from `FieldMapping`, build `SourceEvent`, and return `400` when a required path is missing. Registration through an admin endpoint (issuing the key, storing its hash in a `Sources` table) replaces the configuration section.

## 3a. Real-time notifications
### Server -> open browser
- **Decision:** one SignalR hub at `/hubs/events`. After an event is stored, `NotificationService` sends `EventCreated` to every dispatcher with an open connection (`Clients.User(userId)`).
- **Alternatives considered:** Server-Sent Events (one-way, manual routing per user); raw WebSocket (hand-written reconnect and routing); polling or long polling (not immediate, wasted requests).
- **Why:** built-in reconnect, per-user routing, and fallback transports; same stack as the Server.
- **Trade-offs:** an extra client library. The browser cannot send headers on a WebSocket, so the hub - and only the hub - accepts the JWT in the query string.

### How the Server knows each user's state
- **Decision:** `ConnectionTracker` counts open SignalR connections per user in memory (`OnConnectedAsync` / `OnDisconnectedAsync`). One open tab or device is enough to be "connected".
- **Trade-offs:** works for a single Server instance. Several instances need a shared store or a SignalR backplane (Redis).

### Switching between the two notification modes
`NotificationService` decides per recipient at send time: connected -> SignalR; not connected -> Web Push. One recipient's failure is logged and never fails the others or the ingestion, because the event is already stored.

### Browser closed - Web Push
- **Decision:** Web Push with a Service Worker (`public/push-sw.js`) and VAPID keys. The dispatcher clicks "Enable notifications"; the browser subscribes with the Server's public key (`GET api/push/public-key`) and posts the subscription (`POST api/push/subscriptions`). Each device is a separate row in `PushSubscriptions` (unique `Endpoint`), with `p256dh` and `auth` encrypted (AES-GCM). A click on the notification navigates to the URL in the message (`/events` for a dispatcher): an open tab of the app is reused, otherwise a new one opens.
- **Alternatives considered:** SMS (cost, delay, phone numbers to manage); push of an installed mobile app (requires building an app); a hand-written VAPID/encryption implementation (security-sensitive code with no benefit over the `Lib.Net.Http.WebPush` library).
- **Expired subscriptions:** when the push service answers 404/410, the subscription is deleted, so a reset browser does not cause a failed send on every event.
- **Enabling is two steps:** the browser's permission to show notifications, and the Server's copy of the subscription. The button reports "notifications on" only after `POST api/push/subscriptions` succeeds. The client waits for an active Service Worker before subscribing, reuses the browser's existing subscription when it was made with the Server's current public key (otherwise it replaces it), and on any failure shows a message and keeps the button so the dispatcher can retry without a refresh. When permission was granted earlier, every visit saves the subscription again (the Server upserts by endpoint), so a lost row heals itself without a prompt.
- **Trade-offs:** the push goes through the browser vendor's push service (its availability is outside our control), and the payload is limited to a short title, body and URL.

### Supported scenario: closing the tab or window vs exiting the browser
- **Supported:** the dispatcher closes the app's tab, or every browser window, while the browser process itself keeps running. The browser wakes the Service Worker for each push and shows the notification. On Windows, Chrome and Edge can keep running after the last window closes ("Continue running background apps when ... is closed"); this is what makes the closed-window case work.
- **Limitation (desktop):** when the browser process is fully exited (quit from the menu, the process ended, or the computer off), no Service Worker can run, so nothing is shown at that moment. The push service holds the message for a limited time and the browser may show it when it starts again; this depends on the vendor and is not a guarantee. The assignment mentions a fully closed browser; Web Push alone cannot reach a desktop browser that is not running. On Android the operating system wakes the browser, so the gap is mainly on desktop.
- **Fallback channel (design only):** for a dispatcher with no SignalR connection, the Server would record each Web Push it sends and, if the event is still `New` after a configurable time, escalate through a channel that does not depend on the browser: SMS or a phone call (cost, and phone numbers to keep as encrypted personal data), or email (cheap, but slower and easy to miss). The escalation would be a background job on the Server, with the same per-recipient routing as `NotificationService`.

### Missed messages and the dispatcher's list
The client never stops trying to reconnect: it waits 1, 2, 4... seconds, up to 30, for as long as the page is open (SignalR's default gives up after about 40 seconds, which left the status at "offline" until a refresh). The first connection is retried the same way.
- **Decision:** the page subscribes to `EventCreated` before anything else, loads the list over HTTP at once (so it shows even when the hub is unreachable), and loads it again every time the connection comes up, the first connection included. HTTP pages and live messages are merged by `EventId` (newest first), never assigned over the list. The list is paged (`GET api/events?page=&pageSize=`, 50 per page, newest first, ties broken by id so the order is stable) with a "load more" button while the last page was full; after a reconnect every page loaded so far is fetched again.
- **Alternatives considered:** start the HTTP load only after the hub connects (no list at all while the hub is down); buffer live messages until the load ends and then replay them (more state, same result as a merge); keyset paging `before=<receivedAt, id>` (a new API parameter); infinite scroll (more code than a button for the same need).
- **Why:** an event created between the first load and the connection is caught by the second load, and anything sent while disconnected by the load after reconnecting. A response that started before a live message cannot remove it, and an event that comes both ways is shown once. New events only push older ones down, so the next page may repeat an event already shown (removed by the merge) but never skips one.
- **Trade-offs:** one extra request at startup. With offset paging, an event leaving the active list between two "load more" clicks (closed or cancelled, both skeleton today) could shift one event past the page boundary; keyset paging removes that case and should replace it once status changes are implemented.

## 3b. Authentication
- **Decision:** user name and password, hashed with `PasswordHasher<T>` (PBKDF2); a short-lived JWT (30 minutes) signed with a key from the secrets file. Roles are claims; the `Dispatcher` policy protects the dispatcher endpoints. Login is rate limited per client address.
- **Alternatives considered:** cookie sessions (need CSRF protection, harder across origins and for SignalR); an external identity provider (OpenID Connect - right for production, too much setup for this scope).
- **Trade-offs:** no refresh token yet; the user signs in again after the token expires. User management is outside the flow: the first dispatcher is created at startup from the secrets file (`BootstrapDispatcher`).
- User endpoints accept only JWT; the Agent key is accepted only on the ingestion endpoint.

## 4. Event state machine
Defined once, in code, in the Domain (`EventStateMachine`). Every change is saved with time and user in `EventStatusHistory`.
```mermaid
stateDiagram-v2
    [*] --> New
    New --> Assigned
    New --> Cancelled
    Assigned --> InProgress
    Assigned --> Assigned : transfer to another technician
    Assigned --> Cancelled
    InProgress --> WaitingForInfo
    InProgress --> Closed
    InProgress --> Cancelled
    WaitingForInfo --> InProgress
    WaitingForInfo --> Cancelled
    Closed --> [*]
    Cancelled --> [*]
```

## 5. Data model
```mermaid
erDiagram
    Events ||--o{ EventStatusHistory : "has"
    Users |o--o{ Events : "assigned to (technician)"
    Users ||--o{ PushSubscriptions : "one per device"
    Events {
        uniqueidentifier Id PK "EventId from the Agent"
        nvarchar SourceId
        nvarchar SourceEventId
        nvarchar Title
        nvarchar Description
        nvarchar Location
        datetimeoffset ReceivedAt
        nvarchar Status
        nvarchar Priority "Normal, High, Critical"
        uniqueidentifier AssignedTechnicianId FK "null until assigned"
    }
    Users {
        uniqueidentifier Id PK
        nvarchar UserName "unique"
        nvarchar PasswordHash "PBKDF2, never the password"
        nvarchar Role "Dispatcher, Technician"
    }
    PushSubscriptions {
        bigint Id PK
        uniqueidentifier UserId FK
        nvarchar Endpoint "unique"
        nvarchar P256dh "AES-GCM encrypted"
        nvarchar Auth "AES-GCM encrypted"
        datetimeoffset CreatedAt
    }
    EventStatusHistory {
        bigint Id PK
        uniqueidentifier EventId FK
        nvarchar FromStatus
        nvarchar ToStatus
        datetimeoffset ChangedAt
        uniqueidentifier ChangedByUserId
    }
    OutboxEvents {
        uniqueidentifier EventId PK
        nvarchar SourceId "unique with SourceEventId"
        nvarchar SourceEventId
        nvarchar Payload
        nvarchar Status
        int AttemptCount
        datetimeoffset NextAttemptAt
    }
```
Indexes: `Events(Status)` for the active list, `Events(AssignedTechnicianId)` for a technician's list, `EventStatusHistory(EventId)`.
Planned with the notes skeleton: an append-only `EventNotes` table (`EventId`, `AuthorUserId`, `Text`, `CreatedAt`).
`OutboxEvents` lives in the Agent database. The Server has no unique index on `SourceId` + `SourceEventId`: the Agent deduplicates those, and a second constraint could turn a lost-outbox edge case into endless retries.

## 6. Security
| Channel / data | Protection |
|---|---|
| Source -> Agent | HTTPS; per-source key, stored as a SHA-256 hash, compared in constant time |
| Agent -> Server | HTTPS; dedicated Agent key from the secrets file, constant-time compare |
| Server -> Angular | HTTPS / WSS; JWT; every endpoint requires authentication by default |
| Server -> browser push service | HTTPS; the payload is encrypted for the subscribed browser (`p256dh`/`auth`) and signed with VAPID |
| Agent / Server -> SQL Server | TLS (`Encrypt=True`). Development uses `TrustServerCertificate=True` for the local self-signed certificate; production uses a trusted certificate and removes it |
| Listening ports | The Agent and the Server listen on HTTPS only (no HTTP port in the launch profiles), so a key is never sent in clear text; HSTS outside Development |
| Angular dev server | `ng serve` on `http://localhost:4200` serves only static files in development; every API and hub call goes to the Server over HTTPS. In production the built app is served over HTTPS |
| Permissions | Dispatcher vs technician enforced in the Server, not only in the client |
| Secrets | One private file outside the repo, path in `FIELDEVENTS_SECRETS_PATH` |
| Passwords | Hashed (`PasswordHasher<T>`) |
| Push subscription keys | Encrypted (AES-GCM) |

## 7. Availability and failure handling
| Component down | Behavior |
|---|---|
| Server | The Agent keeps accepting events into its outbox and retries until the Server is back; each event arrives once (idempotent `EventId`). |
| Agent | Sources get no `202` and must resend; nothing accepted earlier is lost (it is in the outbox). |
| SQL Server instance | Both the Agent and the Server stop accepting events (shared-instance trade-off). |
| Browser tab or window closed (browser still running) | Web Push through the Service Worker. |
| Browser process fully exited (desktop) | No notification at that moment (limitation, section 3a); the events are in the list at the next sign-in. |
| Client connection lost | The status shows "not connected"; SignalR keeps reconnecting with backoff (up to 30 seconds between attempts), then the status returns to "connected" and the loaded pages are fetched again and merged by `EventId`. |

## 8. Trade-offs and known limitations
- At-least-once delivery from the Agent; exactly-once storage comes from Server idempotency.
- In-memory connection tracking works for a single Server instance; several instances need a backplane.
- Local development and integration tests use a local SQL Server instance; Docker is not required.
- No refresh token: the user signs in again after 30 minutes.
- Sources are registered in configuration, not through an admin screen; a new source needs an Agent restart.
- Two concurrent deliveries of the same `EventId` can both pass the "already exists" check; the second insert hits the primary key and returns 500. The Agent treats that as transient, retries, and gets `200 OK` - so the race heals itself without a lock.
- Likewise, a source sending the same `SourceEventId` twice at the same moment hits the outbox unique index and gets 500 instead of 409; resending returns the existing `EventId`.
- The creation of an event (status `New`) is not a history row: no user made it. The history records every change made by a user.

## 9. Implemented vs skeleton
| Area | State | How it would be completed |
|---|---|---|
| Source -> Agent -> Server -> DB -> dispatcher (SignalR) | Implemented, tested end to end | - |
| State machine + status history | Implemented in the Domain, unit tested; history read by `GET api/events/{id}/history` (oldest first, with the user name) | - |
| Assignment and transfer in the Domain (`FieldEvent.AssignTo`, `AssignedTechnicianId`, `Priority`) | Implemented, unit tested, in the database | - |
| Assignment, transfer, technician request, available events (`IAssignmentService`) | Skeleton | Load the event, call `FieldEvent.AssignTo`, save, then `INotificationService.NotifyEventAssignedAsync` / `NotifyEventTransferredAsync` (both technicians) |
| Status change by a dispatcher (close, cancel) or a technician, priority, notes (`IEventUpdateService`) | Skeleton | Same pattern; ownership check: a technician may change only events assigned to them; notes go to an append-only `EventNotes` table and `NotifyTechnicianUpdateAsync` |
| Assignment and update notifications (`INotificationService`) | Skeleton (signatures) | Reuse the per-recipient routing of `NotifyEventCreatedAsync`: SignalR if connected, otherwise Web Push |
| Technician board (`ITechnicianBoard`) | Skeleton | Technicians from `Users` + `IConnectionTracker.IsConnected` + their active events, in one SQL query |
| Web Push for a dispatcher whose tab or window is closed (browser still running) | Implemented | - |
| Notification when the desktop browser is fully exited | Limitation, fallback channel designed only | Escalation by SMS or email for an event still `New` after a set time (section 3a) |
| Field mapping (`FieldMappingAdapter`) | Skeleton | See section 3 |
| Separate screen per user type, routing by role | Implemented (`roleGuard`); technician screen is a skeleton | List `GET api/technician/events` with status and note actions, live through the same `RealtimeService` |
| Status history in the UI | Implemented on the dispatcher list (`EventHistory`, opened per row) | The technician screen reuses `EventHistory` for their own events, through a technician endpoint that checks ownership |

Skeleton endpoints already carry their final authorization (dispatcher vs technician policy), so permissions are enforced by the Server from day one; calling them returns 500 until the service is implemented.

## 10. Bonus: offline support (design only)
### What is stored on the device
- The technician's assigned events and their latest known state, in **IndexedDB** (structured, large enough, survives restarts; `localStorage` is too small and synchronous).
- An **outbox of actions** taken while offline (status change, note), each with a client-generated `ActionId`, the event id, the status the technician saw (`BaseStatus`), and the time.
- The app shell is cached by the **Service Worker**, so the screen opens without a network.

### Synchronization when the connection returns
1. The client sends the outbox in order to a sync endpoint. `ActionId` makes each action idempotent - the same pattern as the Agent's `EventId`.
2. The Server applies each action through the same state machine, so an offline action can never skip the rules.
3. The client then reloads its events over HTTP and reconnects SignalR, as after any reconnect.

### Conflicts (the event changed on the Server and offline)
- Each action carries `BaseStatus`. If the event's current status still equals it, the action applies.
- If not, the Server checks whether the transition is still valid from the current status:
  - valid and harmless (e.g. a note, or InProgress -> Closed when it is still InProgress) -> apply;
  - invalid (e.g. the dispatcher cancelled or transferred the event meanwhile) -> **reject** and return the current state. The dispatcher's decision wins, because they own assignment.
- Rejected actions are shown to the technician with the reason, never silently dropped. Notes are append-only, so they never conflict.
- **Trade-off:** "server wins on conflict" is simple and safe for a lifecycle with clear ownership; a field-level merge (CRDT-style) is not justified for small status updates.
