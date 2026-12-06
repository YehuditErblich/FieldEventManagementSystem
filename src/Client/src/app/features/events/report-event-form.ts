import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { EventsApi } from './events.api';

/** Must match EventFieldLimits on the Server. */
const titleMaxLength = 200;
const descriptionMaxLength = 2000;
const locationMaxLength = 300;

/**
 * Lets the dispatcher report an event by hand. The new event reaches the list through the same real-time
 * notification as any other event, so the form does not add it to the list itself.
 */
@Component({
  selector: 'app-report-event-form',
  imports: [ReactiveFormsModule],
  templateUrl: './report-event-form.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ReportEventForm {
  private readonly api = inject(EventsApi);

  protected readonly titleMaxLength = titleMaxLength;
  protected readonly descriptionMaxLength = descriptionMaxLength;
  protected readonly locationMaxLength = locationMaxLength;

  protected readonly form = inject(FormBuilder).nonNullable.group({
    title: ['', [Validators.required, Validators.maxLength(titleMaxLength)]],
    description: ['', Validators.maxLength(descriptionMaxLength)],
    location: ['', [Validators.required, Validators.maxLength(locationMaxLength)]],
  });

  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly sent = signal(false);

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { title, description, location } = this.form.getRawValue();
    this.submitting.set(true);
    this.error.set(null);
    this.sent.set(false);

    this.api.report({ title, description: description || null, location }).subscribe({
      next: () => {
        this.form.reset();
        this.sent.set(true);
        this.submitting.set(false);
      },
      error: () => {
        this.error.set('The event could not be sent. Please try again.');
        this.submitting.set(false);
      },
    });
  }
}
