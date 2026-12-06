import { Routes } from '@angular/router';
import { roleGuard } from './core/auth/auth.guard';

export const routes: Routes = [
  { path: 'login', loadComponent: () => import('./features/login/login').then((m) => m.Login) },
  {
    path: 'events',
    canActivate: [roleGuard('Dispatcher')],
    loadComponent: () => import('./features/events/event-list').then((m) => m.EventList),
  },
  {
    path: 'technician',
    canActivate: [roleGuard('Technician')],
    loadComponent: () =>
      import('./features/technician/technician-events').then((m) => m.TechnicianEvents),
  },
  { path: '', pathMatch: 'full', redirectTo: 'events' },
  { path: '**', redirectTo: 'events' },
];
