<script setup lang="ts">
import { onBeforeUnmount, onMounted, ref } from 'vue'
import { Bell, BellOff, BellRing, CheckCheck, Send } from 'lucide-vue-next'
import { useNotificationsStore } from '../stores/notifications'
import type { NotificationLogItem } from '../types'

const emit = defineEmits<{
  selectTodo: [todoId: string]
}>()

const notifications = useNotificationsStore()
const open = ref(false)
const containerRef = ref<HTMLElement | null>(null)

function togglePanel() {
  open.value = !open.value
  if (open.value) {
    void notifications.fetchNotifications()
  }
}

function handleOutsideClick(event: MouseEvent) {
  if (!open.value || !containerRef.value) return
  if (!containerRef.value.contains(event.target as Node)) {
    open.value = false
  }
}

function handleKeydown(event: KeyboardEvent) {
  if (event.key === 'Escape' && open.value) {
    open.value = false
  }
}

onMounted(() => {
  document.addEventListener('click', handleOutsideClick)
  document.addEventListener('keydown', handleKeydown)
})

onBeforeUnmount(() => {
  document.removeEventListener('click', handleOutsideClick)
  document.removeEventListener('keydown', handleKeydown)
})

async function handleClickItem(item: NotificationLogItem) {
  await notifications.markAsRead(item.id)
  if (item.todoId) {
    emit('selectTodo', item.todoId)
    open.value = false
  }
}

function formatRelativeTime(iso: string): string {
  const date = new Date(iso)
  if (Number.isNaN(date.getTime())) return ''
  const diffSec = Math.max(0, Math.floor((Date.now() - date.getTime()) / 1000))
  if (diffSec < 60) return 'Vừa xong'
  if (diffSec < 3600) return `${Math.floor(diffSec / 60)} phút trước`
  if (diffSec < 86400) return `${Math.floor(diffSec / 3600)} giờ trước`
  return date.toLocaleString('vi-VN', {
    day: '2-digit',
    month: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
    hour12: false,
  })
}
</script>

<template>
  <div ref="containerRef" class="relative">
    <button
      type="button"
      class="relative inline-flex items-center justify-center rounded-xl border border-slate-200 p-2 text-slate-700 transition hover:bg-slate-50"
      :class="{ 'border-indigo-300 bg-indigo-50/70 text-indigo-700': open }"
      aria-label="Thông báo"
      @click="togglePanel"
    >
      <BellRing v-if="notifications.isDeviceSubscribed" class="h-4 w-4 text-indigo-600" />
      <Bell v-else class="h-4 w-4" />
      <span
        v-if="notifications.unreadCount > 0"
        class="absolute -right-1.5 -top-1.5 flex h-5 min-w-5 items-center justify-center rounded-full bg-rose-600 px-1 text-[10px] font-bold text-white shadow-xs"
      >
        {{ notifications.unreadCount > 9 ? '9+' : notifications.unreadCount }}
      </span>
    </button>

    <div
      v-if="open"
      class="absolute right-0 z-40 mt-2 w-[340px] max-w-[calc(100vw-2rem)] overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-xl"
    >
      <!-- Header -->
      <div class="flex items-center justify-between border-b border-slate-100 px-4 py-3">
        <div>
          <h3 class="text-sm font-semibold text-slate-900">Thông báo</h3>
          <p class="text-[11px] text-slate-500">
            {{
              notifications.isDeviceSubscribed
                ? `Web Push đang bật (${notifications.subscribedDeviceCount} thiết bị)`
                : 'Chưa bật Web Push trên thiết bị này'
            }}
          </p>
        </div>

        <button
          v-if="notifications.unreadCount > 0"
          type="button"
          class="inline-flex items-center gap-1 rounded-lg px-2 py-1 text-xs font-medium text-indigo-600 transition hover:bg-indigo-50"
          @click="notifications.markAllAsRead()"
        >
          <CheckCheck class="h-3.5 w-3.5" />
          Đọc tất cả
        </button>
      </div>

      <!-- Web Push Controls -->
      <div class="border-b border-slate-100 bg-slate-50/70 px-4 py-3">
        <div class="flex flex-wrap items-center gap-2">
          <button
            v-if="!notifications.isDeviceSubscribed"
            type="button"
            :disabled="notifications.pushBusy || !notifications.pushSupported"
            class="inline-flex items-center gap-1.5 rounded-lg bg-indigo-600 px-3 py-1.5 text-xs font-semibold text-white transition hover:bg-indigo-700 disabled:cursor-not-allowed disabled:opacity-50"
            @click="notifications.enablePush()"
          >
            <BellRing class="h-3.5 w-3.5" />
            {{ notifications.pushBusy ? 'Đang xử lý...' : 'Bật thông báo đẩy' }}
          </button>

          <button
            v-else
            type="button"
            :disabled="notifications.pushBusy"
            class="inline-flex items-center gap-1.5 rounded-lg border border-slate-200 bg-white px-2.5 py-1.5 text-xs font-medium text-slate-700 transition hover:bg-slate-100 disabled:opacity-50"
            @click="notifications.disablePush()"
          >
            <BellOff class="h-3.5 w-3.5" />
            Tắt trên máy này
          </button>

          <button
            type="button"
            :disabled="notifications.pushBusy || !notifications.isDeviceSubscribed"
            class="inline-flex items-center gap-1 rounded-lg border border-indigo-200 bg-white px-2.5 py-1.5 text-xs font-medium text-indigo-700 transition hover:bg-indigo-50 disabled:cursor-not-allowed disabled:opacity-40"
            @click="notifications.sendTestPush()"
          >
            <Send class="h-3.5 w-3.5" />
            Gửi thử
          </button>
        </div>

        <p v-if="!notifications.pushSupported" class="mt-2 text-[11px] text-amber-700">
          Trình duyệt này không hỗ trợ Web Push (trên iOS Safari hãy chọn "Thêm vào màn hình chính" trước).
        </p>
        <p
          v-else-if="!notifications.serverPushEnabled"
          class="mt-2 text-[11px] text-slate-500"
        >
          Server chưa cấu hình khóa VAPID — lịch nhắc vẫn hiển thị trong ứng dụng này.
        </p>
        <p
          v-else-if="notifications.pushPermission === 'denied'"
          class="mt-2 text-[11px] text-rose-600"
        >
          Quyền thông báo đang bị chặn trong trình duyệt. Hãy bật lại trong Cài đặt trang web.
        </p>

        <div
          v-if="notifications.pushError"
          class="mt-2 rounded-lg border border-rose-200 bg-rose-50 px-2.5 py-1.5 text-[11px] text-rose-700"
        >
          {{ notifications.pushError }}
        </div>
        <div
          v-if="notifications.pushSuccessMessage"
          class="mt-2 rounded-lg border border-emerald-200 bg-emerald-50 px-2.5 py-1.5 text-[11px] text-emerald-700"
        >
          {{ notifications.pushSuccessMessage }}
        </div>
      </div>

      <!-- Notification List -->
      <div class="max-h-80 overflow-y-auto divide-y divide-slate-100">
        <div
          v-if="notifications.items.length === 0"
          class="px-4 py-8 text-center text-xs text-slate-500"
        >
          Chưa có thông báo nào.
        </div>

        <button
          v-for="item in notifications.items"
          :key="item.id"
          type="button"
          class="flex w-full items-start gap-2.5 px-4 py-3 text-left transition hover:bg-slate-50"
          :class="{ 'bg-indigo-50/40': !item.isRead }"
          @click="handleClickItem(item)"
        >
          <span
            class="mt-1.5 h-2 w-2 shrink-0 rounded-full"
            :class="item.isRead ? 'bg-slate-200' : 'bg-indigo-600'"
          />
          <div class="min-w-0 flex-1">
            <div class="truncate text-xs font-semibold text-slate-900">{{ item.title }}</div>
            <p class="mt-0.5 line-clamp-2 text-xs text-slate-600">{{ item.body }}</p>
            <div class="mt-1 flex items-center gap-2 text-[10px] text-slate-400">
              <span>{{ formatRelativeTime(item.createdAt) }}</span>
              <span v-if="item.pushStatus === 'sent'" class="text-emerald-600">· Đã gửi Push</span>
              <span v-else-if="item.pushStatus === 'no_subscription'" class="text-slate-400">· Trong app</span>
            </div>
          </div>
        </button>
      </div>
    </div>
  </div>
</template>
