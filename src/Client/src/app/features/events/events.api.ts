import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { FieldEvent, ManualEventRequest, ReportedEvent, StatusChange } from './event.models';

@Injectable({ providedIn: 'root' })
export class EventsApi {
  private readonly http = inject(HttpClient);
  private readonly eventsUrl = `${environment.apiUrl}/api/events`;

  /** One page of the active events, newest first. `page` starts at 1. */
  listActive(page: number, pageSize: number): Observable<FieldEvent[]> {
    return this.http.get<FieldEvent[]>(this.eventsUrl, { params: { page, pageSize } });
  }

  report(request: ManualEventRequest): Observable<ReportedEvent> {
    return this.http.post<ReportedEvent>(this.eventsUrl, request);
  }

  history(eventId: string): Observable<StatusChange[]> {
    return this.http.get<StatusChange[]>(`${this.eventsUrl}/${eventId}/history`);
  }
}
