// Receives Web Push messages from the Server. The browser runs this worker even when no tab of the app is open.

self.addEventListener('push', (event) => {
  const message = event.data?.json() ?? {};
  event.waitUntil(
    self.registration.showNotification(message.title ?? 'Field events', {
      body: message.body,
      data: { url: message.url ?? '/' },
    }),
  );
});

// A click navigates to the screen in the message: an open tab of the app is reused, otherwise a new one opens.
// Only tabs this worker controls are reused, because navigate() works only on them.
self.addEventListener('notificationclick', (event) => {
  event.notification.close();
  const url = new URL(event.notification.data.url, self.location.origin).href;
  event.waitUntil(
    self.clients.matchAll({ type: 'window' }).then((windows) => {
      const open = windows.find((client) => client.url.startsWith(self.location.origin));
      return open ? open.focus().then(() => open.navigate(url)) : self.clients.openWindow(url);
    }),
  );
});
