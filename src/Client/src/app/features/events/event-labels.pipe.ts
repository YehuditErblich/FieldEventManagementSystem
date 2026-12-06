import { Pipe, PipeTransform } from '@angular/core';

/** Display names for the values the Server sends as English enum names (EventStatus, EventPriority). */
const labels: Readonly<Record<string, string>> = {
  New: 'חדש',
  Assigned: 'הוקצה',
  InProgress: 'בטיפול',
  WaitingForInfo: 'ממתין למידע',
  Closed: 'סגור',
  Cancelled: 'בוטל',
  Normal: 'רגילה',
  High: 'גבוהה',
  Critical: 'קריטית',
};

/** Shows a status or priority in Hebrew; an unknown value is shown as it came, so a new enum value is still visible. */
@Pipe({ name: 'eventLabel' })
export class EventLabelPipe implements PipeTransform {
  transform(value: string): string {
    return labels[value] ?? value;
  }
}
