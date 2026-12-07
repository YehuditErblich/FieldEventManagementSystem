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
import { finalize, forkJoin } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { PushService } from '../../core/push/push.service';
import { RealtimeService } from '../../core/realtime/realtime.service';
import { FieldEvent } from './event.models';
import { EventsApi } from './events.api';
import { EventHistory } from './event-history';
import { EventLabelPipe } from './event-labels.pipe';
import { ReportEventForm } from './report-event-form';

const pageSize = 50;

/**
 * Adds new events and refreshes known ones by id, newest first. Every load and live message goes through here, so
 * an HTTP response that started before a live message can never remove it, and no event is shown twice.
 */
function mergeEvents(current: FieldEvent[], incoming: FieldEvent[]): FieldEvent[] {
  const byId = new Map(current.map((e) => [e.id, e]));
  incoming.forEach((e) => byId.set(e.id, e));
  return [...byId.values()].sort((a, b) => Date.parse(b.receivedAt) - Date.parse(a.receivedAt));
}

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
  private pagesLoaded = 0;

  protected readonly realtime = inject(RealtimeService);
  protected readonly push = inject(PushService);
  protected readonly userName = this.auth.userName;
  protected readonly events = signal<FieldEvent[]>([]);
  protected readonly newEventIds = signal<ReadonlySet<string>>(new Set());
  protected readonly loadError = signal(false);
  protected readonly openHistoryId = signal<string | null>(null);
  protected readonly hasMore = signal(false);
  protected readonly loadingMore = signal(false);

  ngOnInit(): void {
    this.realtime.eventCreated
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((fieldEvent) => this.addLive(fieldEvent));

    // Loading again once the connection is up catches anything created before the page was listening.
    this.realtime.opened
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.reload());

    // The first load does not wait for the connection, so the list shows even when the hub is unreachable.
    this.reload();
    void this.realtime.start();
    void this.push.restore();
  }

  /** Shows the history of one event at a time; a second click on the same event hides it. */
  protected toggleHistory(eventId: string): void {
    this.openHistoryId.update((openId) => (openId === eventId ? null : eventId));
  }

  protected loadMore(): void {
    this.loadingMore.set(true);
    this.api
      .listActive(this.pagesLoaded + 1, pageSize)
      .pipe(finalize(() => this.loadingMore.set(false)))
      .subscribe({
        next: (page) => {
          this.pagesLoaded++;
          this.addLoaded(page, page);
        },
        error: () => this.loadError.set(true),
      });
  }

  protected async logout(): Promise<void> {
    await this.realtime.stop();
    this.auth.logout();
    await this.router.navigate(['/login']);
  }

  /**
   * Fetches again every page shown so far. Events created while offline are the newest, so they land in these pages;
   * the events they push further down are already in the list, and the next "load more" continues from there.
   */
  private reload(): void {
    const pages = Math.max(this.pagesLoaded, 1);
    forkJoin(Array.from({ length: pages }, (_, i) => this.api.listActive(i + 1, pageSize))).subscribe({
      next: (results) => {
        this.pagesLoaded = Math.max(this.pagesLoaded, pages);
        this.addLoaded(results.flat(), results[results.length - 1]);
      },
      error: () => this.loadError.set(true),
    });
  }

  /** A last page shorter than the page size means there is nothing further to load. */
  private addLoaded(events: FieldEvent[], lastPage: FieldEvent[]): void {
    this.events.update((current) => mergeEvents(current, events));
    this.hasMore.set(lastPage.length === pageSize);
    this.loadError.set(false);
  }

  private addLive(fieldEvent: FieldEvent): void {
    this.events.update((events) => mergeEvents(events, [fieldEvent]));
    this.newEventIds.update((ids) => new Set(ids).add(fieldEvent.id));
  }
}
