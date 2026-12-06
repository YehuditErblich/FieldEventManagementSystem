import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';

/**
 * The technician's own screen. Skeleton - see docs/architecture.md: it will list the technician's assigned events
 * (GET api/technician/events) with status changes and notes, and update live through the same RealtimeService.
 */
@Component({
  selector: 'app-technician-events',
  templateUrl: './technician-events.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TechnicianEvents {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly userName = this.auth.userName;

  protected async logout(): Promise<void> {
    this.auth.logout();
    await this.router.navigate(['/login']);
  }
}
