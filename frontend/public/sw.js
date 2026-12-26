self.addEventListener('install', () => {
  self.skipWaiting()
})

self.addEventListener('activate', (event) => {
  event.waitUntil(self.clients.claim())
})

self.addEventListener('push', (event) => {
  let payload = {
    title: 'TodoFlow — Nhắc việc',
    body: 'Bạn có một công việc cần chú ý.',
    url: '/todos',
    todoId: null,
    notificationId: null,
  }

  if (event.data) {
    try {
      const parsed = event.data.json()
      payload = { ...payload, ...parsed }
    } catch {
      const text = event.data.text()
      if (text) {
        payload.body = text
      }
    }
  }

  const options = {
    body: payload.body,
    icon: '/favicon.svg',
    badge: '/favicon.svg',
    tag: payload.notificationId ? `todoflow-${payload.notificationId}` : 'todoflow-reminder',
    data: {
      url: payload.url || '/todos',
      todoId: payload.todoId || null,
      notificationId: payload.notificationId || null,
    },
  }

  event.waitUntil(self.registration.showNotification(payload.title, options))
})

self.addEventListener('notificationclick', (event) => {
  event.notification.close()
  const targetUrl = (event.notification.data && event.notification.data.url) || '/todos'
  const absoluteTarget = new URL(targetUrl, self.location.origin).href

  event.waitUntil(
    self.clients.matchAll({ type: 'window', includeUncontrolled: true }).then((windowClients) => {
      for (const client of windowClients) {
        if (client.url.startsWith(self.location.origin)) {
          if ('navigate' in client && typeof client.navigate === 'function') {
            return client.navigate(absoluteTarget).then((navigated) => (navigated ? navigated.focus() : client.focus()))
          }
          return client.focus()
        }
      }
      if (self.clients.openWindow) {
        return self.clients.openWindow(absoluteTarget)
      }
      return undefined
    }),
  )
})
