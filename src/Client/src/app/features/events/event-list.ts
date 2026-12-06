import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DatePipe } from '@angular/common';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { PushService } from '../../core/push/push.service';
import { RealtimeService } from '../../core/realtime/realtime.service';
import { FieldEvent } from './event.models';
import { EventsApi } from './events.api';
import { EventHistory } from './event-history';
import { EventLabelPipe } from './event-labels.pipe';
import { ReportEventForm } from './report-event-form';

@Component({
  selector: 'app-event-list',
  imports: [DatePipe, EventHistory, EventLabelPipe, ReportEventForm],
  templateUrl: './event-list.html',
  styleUrl: './event-list.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EventList implements OnInit {
  private readonly api = inject(EventsApi);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly realtime = inject(RealtimeService);
  protected readonly push = inject(PushService);
  protected readonly userName = this.auth.userName;
  protected readonly events = signal<FieldEvent[]>([]);
  protected readonly newEventIds = signal<ReadonlySet<string>>(new Set());
  protected readonly loadError = signal(false);
  protected readonly openHistoryId = signal<string | null>(null);

  ngOnInit(): void {
    this.realtime.eventCreated
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((fieldEvent) => this.addLive(fieldEvent));

    // Anything that arrived while the connection was down is picked up by reloading the list.
    this.realtime.reconnected
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.load());

    this.load();
    void this.realtime.start();
  }

  /** Shows the history of one event at a time; a second click on the same event hides it. */
  protected toggleHistory(eventId: string): void {
    this.openHistoryId.update((openId) => (openId === eventId ? null : eventId));
  }

  protected async logout(): Promise<void> {
    await this.realtime.stop();
    this.auth.logout();
    await this.router.navigate(['/login']);
  }

  private load(): void {
    this.api.listActive().subscribe({
      next: (events) => {
        this.events.set(events);
        this.loadError.set(false);
      },
      error: () => this.loadError.set(true),
    });
  }

  private addLive(fieldEvent: FieldEvent): void {
    this.events.update((events) =>
      events.some((e) => e.id === fieldEvent.id) ? events : [fieldEvent, ...events],
    );
    this.newEventIds.update((ids) => new Set(ids).add(fieldEvent.id));
  }
}
