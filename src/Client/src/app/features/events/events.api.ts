import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { FieldEvent } from './event.models';

@Injectable({ providedIn: 'root' })
export class EventsApi {
  private readonly http = inject(HttpClient);

  listActive(): Observable<FieldEvent[]> {
    return this.http.get<FieldEvent[]>(`${environment.apiUrl}/api/events`);
  }
}
