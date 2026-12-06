import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';

const workerPath = '/push-sw.js';
const pushUrl = `${environment.apiUrl}/api/push`;

/**
 * Subscribes this browser to Web Push, so the Server can notify the user while no tab of the app is open.
 * The subscription belongs to the browser, so the Server keeps one per device.
 */
@Injectable({ providedIn: 'root' })
export class PushService {
  private readonly http = inject(HttpClient);

  readonly supported = 'serviceWorker' in navigator && 'PushManager' in window;
  readonly permission = signal<NotificationPermission>(
    this.supported ? Notification.permission : 'denied',
  );

  async enable(): Promise<void> {
    const permission = await Notification.requestPermission();
    this.permission.set(permission);
    if (permission !== 'granted') {
      return;
    }

    const registration = await navigator.serviceWorker.register(workerPath);
    const publicKey = await firstValueFrom(
      this.http.get(`${pushUrl}/public-key`, { responseType: 'text' }),
    );
    const subscription = await registration.pushManager.subscribe({
      userVisibleOnly: true,
      applicationServerKey: publicKey,
    });

    await firstValueFrom(this.http.post(`${pushUrl}/subscriptions`, toRequest(subscription)));
  }
}

function toRequest(subscription: PushSubscription): {
  endpoint: string;
  p256dh: string;
  auth: string;
} {
  const { endpoint, keys } = subscription.toJSON();
  return { endpoint: endpoint ?? '', p256dh: keys?.['p256dh'] ?? '', auth: keys?.['auth'] ?? '' };
}
