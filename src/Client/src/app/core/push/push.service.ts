import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';

const workerPath = '/push-sw.js';
const pushUrl = `${environment.apiUrl}/api/push`;

/**
 * off: not enabled yet (or the permission prompt was dismissed); saving: in progress; on: the Server stored this
 * browser's subscription; failed: a step failed and can be retried; blocked: the user denied notifications in the
 * browser, which only the site settings can undo.
 */
export type PushState = 'off' | 'saving' | 'on' | 'failed' | 'blocked';

/**
 * Subscribes this browser to Web Push, so the Server can notify the user while no tab of the app is open.
 * The subscription belongs to the browser, so the Server keeps one per device.
 */
@Injectable({ providedIn: 'root' })
export class PushService {
  private readonly http = inject(HttpClient);

  readonly supported = 'serviceWorker' in navigator && 'PushManager' in window;
  readonly state = signal<PushState>(
    this.supported && Notification.permission === 'denied' ? 'blocked' : 'off',
  );

  /** Saves the subscription again on every visit once allowed, in case the Server lost it; never prompts. */
  async restore(): Promise<void> {
    if (this.supported && Notification.permission === 'granted') {
      await this.enable();
    }
  }

  /**
   * Browser permission and the Server's copy of the subscription are separate steps; the state turns "on" only
   * after the Server has stored it.
   */
  async enable(): Promise<void> {
    if (this.state() === 'saving') {
      return;
    }
    this.state.set('saving');
    try {
      const permission = await Notification.requestPermission();
      if (permission !== 'granted') {
        this.state.set(permission === 'denied' ? 'blocked' : 'off');
        return;
      }

      await navigator.serviceWorker.register(workerPath);
      // A subscription needs an active worker; a fresh registration is still installing.
      const registration = await navigator.serviceWorker.ready;
      const publicKey = await firstValueFrom(
        this.http.get(`${pushUrl}/public-key`, { responseType: 'text' }),
      );
      const subscription = await subscribe(registration, publicKey);
      await firstValueFrom(this.http.post(`${pushUrl}/subscriptions`, toRequest(subscription)));
      this.state.set('on');
    } catch {
      this.state.set('failed');
    }
  }
}

/** Reuses the browser's subscription when it was made with the Server's current key; a new key needs a new one. */
async function subscribe(
  registration: ServiceWorkerRegistration,
  publicKey: string,
): Promise<PushSubscription> {
  const existing = await registration.pushManager.getSubscription();
  if (existing && toBase64Url(existing.options.applicationServerKey) === withoutPadding(publicKey)) {
    return existing;
  }
  await existing?.unsubscribe();
  return registration.pushManager.subscribe({
    userVisibleOnly: true,
    applicationServerKey: publicKey,
  });
}

function toBase64Url(key: ArrayBuffer | null): string {
  const base64 = btoa(String.fromCharCode(...new Uint8Array(key ?? new ArrayBuffer(0))));
  return withoutPadding(base64.replace(/\+/g, '-').replace(/\//g, '_'));
}

function withoutPadding(base64: string): string {
  return base64.replace(/=+$/, '');
}

function toRequest(subscription: PushSubscription): {
  endpoint: string;
  p256dh: string;
  auth: string;
} {
  const { endpoint, keys } = subscription.toJSON();
  return { endpoint: endpoint ?? '', p256dh: keys?.['p256dh'] ?? '', auth: keys?.['auth'] ?? '' };
}
