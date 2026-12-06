import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { DatePipe } from '@angular/common';
import { EventLabelPipe } from './event-labels.pipe';
import { EventsApi } from './events.api';

/** The status changes of one event, oldest first: who moved it, from where to where, and when. */
@Component({
  selector: 'app-event-history',
  imports: [DatePipe, EventLabelPipe],
  templateUrl: './event-history.html',
  styleUrl: './event-history.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EventHistory {
  private readonly api = inject(EventsApi);

  readonly eventId = input.required<string>();

  protected readonly history = rxResource({
    params: () => this.eventId(),
    stream: ({ params: eventId }) => this.api.history(eventId),
  });
}
