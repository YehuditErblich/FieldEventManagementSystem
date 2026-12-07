# Field Event Management System

Field events flow from external sources through a background **Agent** to a central **Server**, are stored in SQL Server, and reach the dispatcher's browser in real time.

- Architecture, decisions, alternatives and trade-offs: [docs/architecture.md](docs/architecture.md)
- Implemented end to end: source -> Agent -> Server -> SQL Server -> dispatcher notified over SignalR. Everything else is a skeleton (see section 9 of the architecture document).

## Repository layout
| Path | What it is |
|---|---|
| `src/Contracts/FieldEvents.Contracts` | Agent <-> Server contract (DTO, field limits, validator) |
| `src/Shared/FieldEvents.Hosting` | Hosting helpers shared by Agent and Server (secrets file, API keys, ProblemDetails) |
| `src/Agent/FieldEvents.Agent` | The Agent: ingestion API, outbox, delivery worker, sources |
| `src/Server/*` | The Server in four layers: Domain, Application, Infrastructure, Api |
| `src/Client` | Angular 20 client |
| `tests/FieldEvents.UnitTests` | State machine, retry policy, outbox, sources, connection tracking |
| `tests/FieldEvents.IntegrationTests` | Real Agent and Server against SQL Server, including the full flow |

## Prerequisites
- .NET 10 SDK
- SQL Server (Express is enough). The examples use `.\SQLEXPRESS` with Windows authentication.
- Node.js 20 or later
- A trusted development certificate: `dotnet dev-certs https --trust`

Docker is not needed.

## 1. Secrets file
Secrets never live in the repository. Create a private file outside it, shaped like [secrets.example.json](secrets.example.json), and point the environment variable `FIELDEVENTS_SECRETS_PATH` at it.

```powershell
$dir = "$env:USERPROFILE\.fieldevents"
New-Item -ItemType Directory -Force $dir | Out-Null
[Environment]::SetEnvironmentVariable("FIELDEVENTS_SECRETS_PATH", "$dir\secrets.json", "User")
```

Fill in:
| Key | Value |
|---|---|
| `ConnectionStrings:Default` | Server database, e.g. `Server=.\SQLEXPRESS;Database=FieldEvents;Trusted_Connection=True;TrustServerCertificate=True` |
| `ConnectionStrings:Agent` | Agent database, same instance, `Database=FieldEventsAgent` |
| `AgentAuth:ApiKey` | A random key of at least 32 characters, shared by the Agent and the Server |
| `Jwt:SigningKey` | A random key of at least 32 characters |
| `Encryption:Key` | Base64 of 32 random bytes (AES-256 key for push subscription keys at rest) |
| `Vapid:PublicKey` / `PrivateKey` | Web Push key pair: `npx web-push generate-vapid-keys` |
| `BootstrapDispatcher:UserName` / `Password` | The first dispatcher account, created at Server startup |
| `Sources:Registered:<sourceId>:KeyHash` | Base64 SHA-256 hash of each source's API key (the key itself is never stored) |

To issue a source key and its hash:
```powershell
$bytes = New-Object byte[] 32
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$key = [Convert]::ToBase64String($bytes)
$hash = [Convert]::ToBase64String([Security.Cryptography.SHA256]::Create().ComputeHash([Text.Encoding]::UTF8.GetBytes($key)))
"Give the source: $key"; "Put in secrets file: $hash"
```

Open a new terminal after setting the environment variable.

## 2. Databases
```powershell
dotnet tool restore
dotnet ef database update -p src/Server/FieldEvents.Infrastructure -s src/Server/FieldEvents.Api
dotnet ef database update -p src/Agent/FieldEvents.Agent -s src/Agent/FieldEvents.Agent
```

## 3. Run
Three terminals:
```powershell
dotnet run --project src/Server/FieldEvents.Api --launch-profile https    # https://localhost:7124
dotnet run --project src/Agent/FieldEvents.Agent --launch-profile https   # https://localhost:7102
cd src/Client; npm install; npm start                                     # http://localhost:4200
```

Sign in at http://localhost:4200 with the bootstrap dispatcher (the UI is in Hebrew, right to left), then report an event as a source:
```powershell
$body = @{ sourceEventId = [guid]::NewGuid().ToString(); title = "Pressure drop"; description = "Below threshold"; location = "Pump station 4" } | ConvertTo-Json
Invoke-RestMethod https://localhost:7102/api/events -Method Post -ContentType "application/json" -Headers @{ "X-Api-Key" = "<source key>" } -Body $body
```
The Agent answers `202 Accepted` with the `EventId`, and the event appears at the top of the dispatcher's list without a refresh. Stop the Server, send another event, and start the Server again: the Agent delivers it once the Server is back, the dispatcher's page reconnects on its own, and the event appears once, without a refresh. The list shows 50 events; **טעינת אירועים נוספים** (Load more) loads the next 50.

### Notifications while the app is closed (Web Push)
Click **הפעלת התראות** (Enable notifications) and allow them. The header shows **התראות פעילות** (Notifications on) only after the Server has stored the subscription; if a step fails, a message appears and the button can be clicked again.

To try it: close the app tab, or every browser window, while the browser itself keeps running, then send an event. The notification appears, and a click opens the dispatcher screen. On Windows, turn on "Continue running background apps" in Chrome or Edge and allow notifications from the browser. A fully exited desktop browser cannot show the notification; see [section 3a](docs/architecture.md#supported-scenario-closing-the-tab-or-window-vs-exiting-the-browser) for the limitation and the designed fallback channel.

## 4. Tests
```powershell
dotnet test                                   # unit + integration (needs the local SQL Server)
cd src/Client; npm test -- --watch=false; npm run lint
```
Integration tests create their own databases (`FieldEvents_IntegrationTests`, `FieldEventsAgent_IntegrationTests`) and never read the secrets file.

## AI usage
AI tools were used throughout, and every proposal was reviewed before it was kept.

| Tool | Used for |
|---|---|
| ChatGPT | The architecture discussion: Agent implementation, Agent <-> Server transport, real-time and push options |
| Claude Code | Writing the project rules (skills), the code, the tests and this documentation, in small reviewed steps |

What was checked, changed or rejected:
- **SQLite for the Agent outbox** (proposed in the architecture discussion) was replaced by SQL Server, because the assignment specifies SQL Server. The trade-off - both components depend on one instance - is documented.
- **Testcontainers** for integration tests was dropped: the assignment does not require Docker, and the reviewer's machine may not have it. Tests use the local SQL Server with dedicated databases.
- **EF Core 11** was rejected after the first install failed: it targets .NET 11, while the project is on .NET 10 LTS. All packages are pinned to 10.0.x.
- **Polling-only delivery** in the Agent was questioned in review ("is this real time or every few seconds?"). It was changed so ingestion wakes the delivery worker immediately; polling remains only for retries and restart recovery. A test proves delivery happens without the poll timer.
- **A unique source index on the Server** was removed: the Agent already deduplicates by source, and a second constraint could make a delivery fail forever in an edge case.
- **The entity name `Event`** was renamed to `FieldEvent` after the analyzer flagged it as a reserved word in other .NET languages.
- **Encrypting everything** was rejected: only truly sensitive fields are protected, and passwords and keys are hashed, not encrypted.
- Generated code was kept only when it could be explained line by line; scaffold leftovers (template controllers, sample pages) were removed.
