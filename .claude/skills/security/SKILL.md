---
name: security
description: Security rules - secrets in a private file outside the repo, encryption of sensitive data, password hashing, authentication, authorization, input handling. Use when touching configuration, secrets, personal data, auth, or any endpoint.
---

# Security

## Secrets - private file outside the project
- All secrets live in one JSON file **outside the repo**, e.g. `C:\Users\<user>\.fieldevents\secrets.json`.
- Its path comes from the environment variable `FIELDEVENTS_SECRETS_PATH`. Loaded in `Program.cs`:
```csharp
var secretsPath = Environment.GetEnvironmentVariable("FIELDEVENTS_SECRETS_PATH");
if (!string.IsNullOrWhiteSpace(secretsPath))
    builder.Configuration.AddJsonFile(secretsPath, optional: false, reloadOnChange: false);
```
- File shape (same keys as `appsettings.json`, values only here):
```json
{
  "ConnectionStrings": { "Default": "..." },
  "Jwt": { "SigningKey": "..." },
  "Encryption": { "Key": "..." },
  "Vapid": { "PublicKey": "...", "PrivateKey": "..." },
  "AgentAuth": { "ApiKey": "..." }
}
```
- `appsettings*.json` in the repo contain **no** secret values - only non-sensitive settings.
- Repo contains `secrets.example.json` with empty values as documentation.
- Production: same keys via environment variables or a secret vault.

## Sensitive data in this project
| Data | Protection |
|---|---|
| User passwords | Hashed (`PasswordHasher<T>`) |
| External source API keys | Hashed (SHA-256), compared in constant time |
| Refresh tokens | Hashed |
| Push subscription keys (`p256dh`, `auth`) | Encrypted (AES-GCM) |
| JWT signing key, VAPID keys, Agent API key, encryption key | Secrets file only |

Encrypt only fields that are truly sensitive; do not encrypt everything by default.

## External sources and the Agent
- Each external source has its own API key, sent in the `X-Api-Key` header to the Agent and stored hashed. Details in skill `agent`.
- The Agent authenticates to the Server with its own dedicated key from the secrets file; the Server ingestion endpoint accepts only that key.

## Sensitive data at rest
- Personal data (ID numbers, phone, address, etc.) encrypted with AES-GCM through an `IEncryptionService` in Infrastructure, applied by an EF Core value converter on marked properties.
- Fields that must be searchable get an additional HMAC-SHA256 hash column for lookups.
- Encryption key comes from the secrets file; never hardcoded.

## Passwords
- Hashed with ASP.NET Core `PasswordHasher<T>` (PBKDF2). Never encrypted, never logged, never returned.

## Authentication & authorization
- JWT bearer with short-lived access tokens + refresh tokens stored hashed in DB.
- `[Authorize]` by default on all controllers (global fallback policy); `[AllowAnonymous]` explicitly where needed.
- Role/policy-based authorization; check resource ownership in services.

## Transport & headers
- HTTPS on every channel: source -> Agent, Agent -> Server, Server -> Angular (API and SignalR). HSTS in production. Strict CORS: only the Angular origin from config.
- Rate limiting on auth endpoints.

## Input & output
- Validate every request DTO (FluentValidation). Parameterized queries only.
- Errors returned as `ProblemDetails` without stack traces or internal details outside Development.
- Never log secrets, tokens, passwords, or decrypted personal data.
