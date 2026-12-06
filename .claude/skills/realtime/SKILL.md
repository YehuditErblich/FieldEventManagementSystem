---
name: realtime
description: Rules for real-time notifications - SignalR hub on the Server, connection tracking, notification routing (SignalR vs Web Push), push subscriptions, and the Angular realtime service. Use when touching the hub, notifications, push, or live updates in the client.
---

# Real-time

## SignalR hub (Server, Api layer)
- One hub: `EventsHub` at `/hubs/events`, `[Authorize]` with JWT.
- The JWT is read from the `access_token` query string **only** for requests to `/hubs/events` (WebSockets cannot send headers).
- Groups by role (`dispatchers`); a single user is reached with `Clients.User(userId)`.
- Message names are constants in one place (`HubMessages.EventCreated`), shared by sender and tests.
- The hub has no business logic; Application raises notifications through `INotificationService`.

## Connection tracking
- `IConnectionTracker` (in-memory, singleton) updated in `OnConnectedAsync` / `OnDisconnectedAsync`, keyed by `UserId`.
- A user with at least one open connection counts as connected.
- Limitation to document: running several Server instances needs a backplane (e.g. Redis) - out of scope.

## Notifications
- `INotificationService.NotifyEventCreatedAsync(...)` decides per recipient:
  - connected -> SignalR;
  - not connected -> Web Push (`WebPushSender`, VAPID via `Lib.Net.Http.WebPush`; subscriptions the push service reports as 404/410 are deleted).
- `IPushSubscriptionStore`: several subscriptions per user (one per device); `p256dh` and `auth` keys stored encrypted (skill `security`). VAPID keys from the secrets file.
- Document the difference between closing a window (Service Worker still receives push) and fully exiting the browser.

## Angular
- One `RealtimeService` in `core/`, built with `HubConnectionBuilder().withAutomaticReconnect()`.
- Incoming events exposed as signals; components never touch the hub connection directly.
- After reconnecting, reload the event list over HTTP so nothing missed while offline is lost.
- Connection starts after login and stops on logout.
