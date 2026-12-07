import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Subject } from 'rxjs';
import { environment } from '../../../environments/environment';
import { PushService } from '../../core/push/push.service';
import { RealtimeService } from '../../core/realtime/realtime.service';
import { EventList } from './event-list';
import { FieldEvent } from './event.models';

const eventsUrl = `${environment.apiUrl}/api/events`;
const pageSize = 50;

function fieldEvent(id: string, minute: number): FieldEvent {
  return {
    id,
    sourceId: 'scada',
    title: id,
    description: null,
    location: 'Pump station 4',
    status: 'New',
    priority: 'Normal',
    assignedTechnicianId: null,
    receivedAt: new Date(Date.UTC(2026, 0, 1, 8, minute)).toISOString(),
  };
}

describe('EventList', () => {
  const eventCreated = new Subject<FieldEvent>();
  const opened = new Subject<void>();
  let fixture: ComponentFixture<EventList>;
  let httpTesting: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [EventList],
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: RealtimeService,
          useValue: { eventCreated, opened, connected: signal(false), start: async () => undefined },
        },
        {
          provide: PushService,
          useValue: { supported: false, state: signal('off'), restore: async () => undefined },
        },
      ],
    });
    httpTesting = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(EventList);
    fixture.detectChanges();
  });

  afterEach(() => httpTesting.verify());

  function expectPage(page: number) {
    return httpTesting.expectOne(
      (req) => req.url === eventsUrl && req.params.get('page') === String(page),
    );
  }

  async function shownTitles(): Promise<string[]> {
    await fixture.whenStable();
    const titles = fixture.nativeElement.querySelectorAll('tbody strong') as NodeListOf<HTMLElement>;
    return Array.from(titles, (title) => title.textContent!.trim());
  }

  it('keeps a live event that arrives while the list request is still open', async () => {
    const request = expectPage(1);

    eventCreated.next(fieldEvent('live', 10));
    request.flush([fieldEvent('stored', 5)]);

    expect(await shownTitles()).toEqual(['live', 'stored']);
  });

  it('loads again when the connection opens and shows each event once', async () => {
    expectPage(1).flush([fieldEvent('first', 5)]);
    eventCreated.next(fieldEvent('live', 10));

    opened.next();
    expectPage(1).flush([fieldEvent('live', 10), fieldEvent('missed', 7), fieldEvent('first', 5)]);

    expect(await shownTitles()).toEqual(['live', 'missed', 'first']);
  });

  it('loads the next page without repeating events already shown', async () => {
    const firstPage = Array.from({ length: pageSize }, (_, i) => fieldEvent(`e${i}`, pageSize - i));
    expectPage(1).flush(firstPage);
    await fixture.whenStable();

    (fixture.nativeElement.querySelector('.load-more') as HTMLButtonElement).click();
    // A live event pushed the last event of page 1 onto page 2.
    expectPage(2).flush([firstPage[pageSize - 1], fieldEvent('older', 0)]);

    const titles = await shownTitles();
    expect(titles.length).toBe(pageSize + 1);
    expect(titles[pageSize]).toBe('older');
    expect(fixture.nativeElement.querySelector('.load-more')).toBeNull();
  });
});
