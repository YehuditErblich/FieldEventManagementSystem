import { Injectable, inject, signal } from '@angular/core';
import { HubConnection, HubConnectionBuilder, HubConnectionState } from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { environment } from '../../../environments/environment';
import { FieldEvent } from '../../features/events/event.models';
import { AuthService } from '../auth/auth.service';

/** Must match HubMessages on the Server. */
const hubRoute = '/hubs/events';
const eventCreatedMessage = 'EventCreated';

/** The single real-time connection to the Server. Components read its signals and never touch the hub directly. */
@Injectable({ providedIn: 'root' })
export class RealtimeService {
  private readonly auth = inject(AuthService);
  private connection: HubConnection | null = null;

  readonly connected = signal(false);

  /** Emits each event the Server pushes as it is created. */
  readonly eventCreated = new Subject<FieldEvent>();

  /** Emits after an automatic reconnect, so pages can reload anything missed while disconnected. */
  readonly reconnected = new Subject<void>();

  async start(): Promise<void> {
    if (this.connection) {
      return;
    }

    const connection = new HubConnectionBuilder()
      .withUrl(`${environment.apiUrl}${hubRoute}`, { accessTokenFactory: () => this.auth.token() ?? '' })
      .withAutomaticReconnect()
      .build();

    connection.on(eventCreatedMessage, (fieldEvent: FieldEvent) => this.eventCreated.next(fieldEvent));
    connection.onreconnecting(() => this.connected.set(false));
    connection.onreconnected(() => {
      this.connected.set(true);
      this.reconnected.next();
    });
    connection.onclose(() => this.connected.set(false));

    this.connection = connection;
    await connection.start();
    this.connected.set(connection.state === HubConnectionState.Connected);
  }

  async stop(): Promise<void> {
    const connection = this.connection;
    this.connection = null;
    await connection?.stop();
  }
}
