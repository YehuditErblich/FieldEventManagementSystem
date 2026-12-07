import { Injectable, inject, signal } from '@angular/core';
import { HubConnection, HubConnectionBuilder } from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { environment } from '../../../environments/environment';
import { FieldEvent } from '../../features/events/event.models';
import { AuthService } from '../auth/auth.service';

/** Must match HubMessages on the Server. */
const hubRoute = '/hubs/events';
const eventCreatedMessage = 'EventCreated';

const maxRetryDelayMs = 30_000;

/** Waits longer after each failed attempt (1s, 2s, 4s...), up to 30 seconds, and never gives up. */
function retryDelay(attempt: number): number {
  return Math.min(1000 * 2 ** attempt, maxRetryDelayMs);
}

/** The single real-time connection to the Server. Components read its signals and never touch the hub directly. */
@Injectable({ providedIn: 'root' })
export class RealtimeService {
  private readonly auth = inject(AuthService);
  private connection: HubConnection | null = null;

  readonly connected = signal(false);

  /** Emits each event the Server pushes as it is created. */
  readonly eventCreated = new Subject<FieldEvent>();

  /**
   * Emits every time the connection comes up, the first time included. From then on `eventCreated` is live, so a
   * page that reloads over HTTP at this moment misses nothing sent before it was listening or while it was offline.
   */
  readonly opened = new Subject<void>();

  async start(): Promise<void> {
    if (this.connection) {
      return;
    }

    // SignalR's default policy stops after four attempts (about 40 seconds), leaving the page offline until a
    // refresh. A Server restart can take longer, so the client keeps trying for as long as the page is open.
    const connection = new HubConnectionBuilder()
      .withUrl(`${environment.apiUrl}${hubRoute}`, {
        accessTokenFactory: () => this.auth.token() ?? '',
      })
      .withAutomaticReconnect({
        nextRetryDelayInMilliseconds: (retry) => retryDelay(retry.previousRetryCount),
      })
      .build();

    connection.on(eventCreatedMessage, (fieldEvent: FieldEvent) =>
      this.eventCreated.next(fieldEvent),
    );
    connection.onreconnecting(() => this.connected.set(false));
    connection.onreconnected(() => this.markConnected());
    connection.onclose(() => this.connected.set(false));

    this.connection = connection;
    await this.connectFirstTime(connection);
  }

  async stop(): Promise<void> {
    const connection = this.connection;
    this.connection = null;
    await connection?.stop();
  }

  /** Automatic reconnect only covers a connection that was up once, so the first start is retried here. */
  private async connectFirstTime(connection: HubConnection): Promise<void> {
    for (let attempt = 0; this.connection === connection; attempt++) {
      try {
        await connection.start();
        this.markConnected();
        return;
      } catch {
        await new Promise((resolve) => setTimeout(resolve, retryDelay(attempt)));
      }
    }
  }

  private markConnected(): void {
    this.connected.set(true);
    this.opened.next();
  }
}
