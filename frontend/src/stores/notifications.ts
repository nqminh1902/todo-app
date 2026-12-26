import { ref } from 'vue'
import { defineStore } from 'pinia'
import { apiRequest } from '../api/client'
import type {
  NotificationListResponse,
  NotificationLogItem,
  PushStatusResponse,
  TestPushResponse,
  VapidPublicKeyResponse,
} from '../types'
import {
  ensureServiceWorkerRegistration,
  extractSubscriptionPayload,
  getExistingPushSubscription,
  isWebPushSupported,
  urlBase64ToUint8Array,
} from '../utils/webPush'

const POLL_INTERVAL_MS = 60_000

export const useNotificationsStore = defineStore('notifications', () => {
  const items = ref<NotificationLogItem[]>([])
  const unreadCount = ref(0)
  const loading = ref(false)

  const pushSupported = ref(isWebPushSupported())
  const pushPermission = ref<NotificationPermission>(
    typeof window !== 'undefined' && 'Notification' in window ? Notification.permission : 'default',
  )
  const serverPushEnabled = ref(false)
  const subscribedDeviceCount = ref(0)
  const isDeviceSubscribed = ref(false)
  const pushBusy = ref(false)
  const pushError = ref<string | null>(null)
  const pushSuccessMessage = ref<string | null>(null)

  let pollTimer: ReturnType<typeof setInterval> | null = null
  let visibilityHandler: (() => void) | null = null

  async function fetchNotifications(): Promise<void> {
    loading.value = true
    try {
      const data = await apiRequest<NotificationListResponse>('/api/notifications?limit=30')
      items.value = data.items
      unreadCount.value = data.unreadCount
    } catch {
      // Keep previous list on transient network failure
    } finally {
      loading.value = false
    }
  }

  async function initPushState(): Promise<void> {
    pushSupported.value = isWebPushSupported()
    pushPermission.value =
      typeof window !== 'undefined' && 'Notification' in window ? Notification.permission : 'default'

    try {
      const status = await apiRequest<PushStatusResponse>('/api/push/subscriptions/status')
      serverPushEnabled.value = status.serverEnabled
      subscribedDeviceCount.value = status.subscribedCount
    } catch {
      serverPushEnabled.value = false
    }

    if (pushSupported.value) {
      try {
        const existing = await getExistingPushSubscription()
        isDeviceSubscribed.value = Boolean(existing)
        // Re-sync existing browser subscription with the currently signed-in account
        if (existing && serverPushEnabled.value) {
          const payload = extractSubscriptionPayload(existing)
          if (payload) {
            await apiRequest<void>('/api/push/subscriptions', {
              method: 'POST',
              body: JSON.stringify(payload),
            })
          }
        }
      } catch {
        isDeviceSubscribed.value = false
      }
    }
  }

  async function enablePush(): Promise<boolean> {
    pushError.value = null
    pushSuccessMessage.value = null

    if (!isWebPushSupported()) {
      pushError.value = 'Trình duyệt hiện tại không hỗ trợ Web Push Notification.'
      return false
    }

    pushBusy.value = true
    try {
      const vapid = await apiRequest<VapidPublicKeyResponse>('/api/push/vapid-public-key')
      serverPushEnabled.value = vapid.enabled
      if (!vapid.enabled || !vapid.publicKey) {
        pushError.value = 'Server chưa cấu hình VAPID keys cho Web Push.'
        return false
      }

      const permission = await Notification.requestPermission()
      pushPermission.value = permission
      if (permission !== 'granted') {
        pushError.value =
          permission === 'denied'
            ? 'Bạn đã chặn quyền thông báo trên trình duyệt. Hãy mở lại trong Cài đặt trang web.'
            : 'Bạn chưa cấp quyền hiển thị thông báo.'
        return false
      }

      const registration = await ensureServiceWorkerRegistration()
      let subscription = await registration.pushManager.getSubscription()
      if (!subscription) {
        subscription = await registration.pushManager.subscribe({
          userVisibleOnly: true,
          applicationServerKey: urlBase64ToUint8Array(vapid.publicKey),
        })
      }

      const payload = extractSubscriptionPayload(subscription)
      if (!payload) {
        pushError.value = 'Không thể đọc khóa mã hóa Web Push từ trình duyệt.'
        return false
      }

      await apiRequest<void>('/api/push/subscriptions', {
        method: 'POST',
        body: JSON.stringify(payload),
      })

      isDeviceSubscribed.value = true
      await refreshPushStatus()
      pushSuccessMessage.value = 'Đã bật thông báo đẩy cho thiết bị này!'
      return true
    } catch (err) {
      pushError.value =
        err instanceof Error ? err.message : 'Không thể kích hoạt thông báo đẩy trên thiết bị này.'
      return false
    } finally {
      pushBusy.value = false
    }
  }

  async function disablePush(silent = false): Promise<void> {
    if (!silent) {
      pushError.value = null
      pushSuccessMessage.value = null
      pushBusy.value = true
    }

    try {
      const existing = await getExistingPushSubscription()
      if (existing) {
        const endpoint = existing.endpoint
        try {
          await apiRequest<void>('/api/push/subscriptions', {
            method: 'DELETE',
            body: JSON.stringify({ endpoint }),
          })
        } catch {
          // Still unsubscribe locally even if backend cleanup fails
        }
        await existing.unsubscribe()
      }
      isDeviceSubscribed.value = false
      if (!silent) {
        await refreshPushStatus()
        pushSuccessMessage.value = 'Đã tắt thông báo đẩy trên thiết bị này.'
      }
    } catch (err) {
      if (!silent) {
        pushError.value = err instanceof Error ? err.message : 'Không thể tắt thông báo đẩy.'
      }
    } finally {
      if (!silent) {
        pushBusy.value = false
      }
    }
  }

  async function sendTestPush(): Promise<void> {
    pushError.value = null
    pushSuccessMessage.value = null
    pushBusy.value = true
    try {
      const res = await apiRequest<TestPushResponse>('/api/push/test', {
        method: 'POST',
      })
      await fetchNotifications()
      if (res.sentCount > 0) {
        pushSuccessMessage.value = `Đã gửi thông báo thử tới ${res.sentCount} thiết bị.`
      } else if (res.pushStatus === 'no_subscription') {
        pushError.value = 'Chưa có thiết bị nào đăng ký nhận thông báo đẩy.'
      } else {
        pushError.value = res.error || 'Không gửi được Web Push (đã lưu vào lịch sử trong ứng dụng).'
      }
    } catch (err) {
      pushError.value = err instanceof Error ? err.message : 'Không thể gửi thông báo thử.'
    } finally {
      pushBusy.value = false
    }
  }

  async function markAsRead(id: string): Promise<void> {
    const target = items.value.find((n) => n.id === id)
    if (target && target.isRead) return

    try {
      await apiRequest<void>(`/api/notifications/${id}/read`, { method: 'PATCH' })
      if (target) {
        target.isRead = true
        target.readAt = new Date().toISOString()
        unreadCount.value = Math.max(0, unreadCount.value - 1)
      }
    } catch {
      // Ignore transient errors
    }
  }

  async function markAllAsRead(): Promise<void> {
    if (unreadCount.value === 0) return
    try {
      await apiRequest<void>('/api/notifications/read-all', { method: 'POST' })
      const now = new Date().toISOString()
      items.value.forEach((n) => {
        n.isRead = true
        n.readAt = n.readAt ?? now
      })
      unreadCount.value = 0
    } catch {
      // Ignore transient errors
    }
  }

  async function refreshPushStatus(): Promise<void> {
    try {
      const status = await apiRequest<PushStatusResponse>('/api/push/subscriptions/status')
      serverPushEnabled.value = status.serverEnabled
      subscribedDeviceCount.value = status.subscribedCount
    } catch {
      // Ignore
    }
  }

  function startPolling(): void {
    stopPolling()
    pollTimer = setInterval(() => {
      if (typeof document === 'undefined' || document.visibilityState === 'visible') {
        void fetchNotifications()
      }
    }, POLL_INTERVAL_MS)

    if (typeof document !== 'undefined') {
      visibilityHandler = () => {
        if (document.visibilityState === 'visible') {
          void fetchNotifications()
        }
      }
      document.addEventListener('visibilitychange', visibilityHandler)
    }
  }

  function stopPolling(): void {
    if (pollTimer) {
      clearInterval(pollTimer)
      pollTimer = null
    }
    if (visibilityHandler && typeof document !== 'undefined') {
      document.removeEventListener('visibilitychange', visibilityHandler)
      visibilityHandler = null
    }
  }

  async function init(): Promise<void> {
    await Promise.all([fetchNotifications(), initPushState()])
    startPolling()
  }

  function clear(): void {
    stopPolling()
    items.value = []
    unreadCount.value = 0
    subscribedDeviceCount.value = 0
    isDeviceSubscribed.value = false
    pushError.value = null
    pushSuccessMessage.value = null
  }

  return {
    items,
    unreadCount,
    loading,
    pushSupported,
    pushPermission,
    serverPushEnabled,
    subscribedDeviceCount,
    isDeviceSubscribed,
    pushBusy,
    pushError,
    pushSuccessMessage,
    init,
    fetchNotifications,
    enablePush,
    disablePush,
    sendTestPush,
    markAsRead,
    markAllAsRead,
    stopPolling,
    clear,
  }
})
