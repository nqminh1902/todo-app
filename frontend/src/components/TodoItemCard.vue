<script setup lang="ts">
import { computed, ref } from 'vue'
import { Bell, Calendar, Check, Pencil, Trash2 } from 'lucide-vue-next'
import type { TodoItem, TodoReminder } from '../types'

const props = defineProps<{
  todo: TodoItem
  busy?: boolean
  highlighted?: boolean
}>()

const emit = defineEmits<{
  toggle: [id: string]
  edit: [todo: TodoItem]
  delete: [id: string]
}>()

const confirmingDelete = ref(false)

const dayLabels: Record<number, string> = {
  0: 'CN',
  1: 'T2',
  2: 'T3',
  3: 'T4',
  4: 'T5',
  5: 'T6',
  6: 'T7',
}

const priorityConfig = computed(() => {
  switch (props.todo.priority) {
    case 'high':
      return { label: 'Cao', classes: 'bg-rose-50 text-rose-700 ring-rose-200' }
    case 'low':
      return { label: 'Thấp', classes: 'bg-sky-50 text-sky-700 ring-sky-200' }
    default:
      return { label: 'Trung bình', classes: 'bg-amber-50 text-amber-700 ring-amber-200' }
  }
})

const formattedDueDate = computed(() => {
  if (!props.todo.dueDate) return null
  const date = new Date(props.todo.dueDate)
  if (Number.isNaN(date.getTime())) return null
  const datePart = date.toLocaleDateString('vi-VN', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
  })
  const timePart = date.toLocaleTimeString('vi-VN', {
    hour: '2-digit',
    minute: '2-digit',
    hour12: false,
  })
  return `${datePart} · ${timePart}`
})

const isOverdue = computed(() => {
  if (!props.todo.dueDate || props.todo.isCompleted) return false
  return new Date(props.todo.dueDate).getTime() < Date.now()
})

function formatReminderLabel(r: TodoReminder): string {
  if (r.type === 'before_due') {
    const mins = r.offsetMinutes ?? 0
    if (mins === 0) return 'Đúng giờ'
    if (mins % 1440 === 0) return `Trước ${mins / 1440} ngày`
    if (mins % 60 === 0) return `Trước ${mins / 60} giờ`
    return `Trước ${mins}p`
  }
  if (r.type === 'daily') {
    return `Mỗi ngày ${r.timeOfDay ?? ''}`.trim()
  }
  if (r.type === 'weekly') {
    const days = r.daysOfWeek.map((d) => dayLabels[d] ?? '?').join(', ')
    return `${days} · ${r.timeOfDay ?? ''}`.trim()
  }
  if (r.customFireAt) {
    const d = new Date(r.customFireAt)
    if (!Number.isNaN(d.getTime())) {
      const dateStr = d.toLocaleDateString('vi-VN', { day: '2-digit', month: '2-digit' })
      const timeStr = d.toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit', hour12: false })
      return `${dateStr} ${timeStr}`
    }
  }
  return 'Nhắc hẹn'
}

const enabledReminders = computed(() => (props.todo.reminders ?? []).filter((r) => r.isEnabled))
</script>

<template>
  <article
    :id="`todo-${todo.id}`"
    class="group flex items-start gap-3.5 rounded-2xl border bg-white p-4 shadow-xs transition hover:border-slate-300 hover:shadow-sm"
    :class="{
      'opacity-70': busy,
      'bg-slate-50/70': todo.isCompleted,
      'border-indigo-500 ring-2 ring-indigo-500/30': highlighted,
      'border-slate-200': !highlighted,
    }"
  >
    <button
      type="button"
      :disabled="busy"
      class="mt-0.5 flex h-5 w-5 shrink-0 items-center justify-center rounded-md border transition"
      :class="
        todo.isCompleted
          ? 'border-indigo-600 bg-indigo-600 text-white'
          : 'border-slate-300 bg-white hover:border-indigo-500'
      "
      :aria-label="todo.isCompleted ? 'Đánh dấu chưa hoàn thành' : 'Đánh dấu hoàn thành'"
      @click="emit('toggle', todo.id)"
    >
      <Check v-if="todo.isCompleted" class="h-3.5 w-3.5 stroke-[3]" />
    </button>

    <div class="min-w-0 flex-1">
      <div class="flex flex-wrap items-center gap-2">
        <h3
          class="break-words text-sm font-semibold text-slate-900 sm:text-[15px]"
          :class="{ 'text-slate-400 line-through': todo.isCompleted }"
        >
          {{ todo.title }}
        </h3>
        <span
          class="inline-flex items-center rounded-full px-2 py-0.5 text-[11px] font-medium ring-1 ring-inset"
          :class="priorityConfig.classes"
        >
          {{ priorityConfig.label }}
        </span>
      </div>

      <p
        v-if="todo.description"
        class="mt-1 break-words text-sm leading-relaxed text-slate-600"
        :class="{ 'text-slate-400 line-through': todo.isCompleted }"
      >
        {{ todo.description }}
      </p>

      <div
        v-if="formattedDueDate || enabledReminders.length > 0"
        class="mt-2.5 flex flex-wrap items-center gap-x-3 gap-y-1.5 text-xs"
      >
        <div v-if="formattedDueDate" class="flex items-center gap-1.5">
          <Calendar class="h-3.5 w-3.5" :class="isOverdue ? 'text-rose-500' : 'text-slate-400'" />
          <span :class="isOverdue ? 'font-medium text-rose-600' : 'text-slate-500'">
            Hạn: {{ formattedDueDate }}
            <span v-if="isOverdue">(Quá hạn)</span>
          </span>
        </div>

        <div v-if="enabledReminders.length > 0" class="flex flex-wrap items-center gap-1.5">
          <span
            v-for="r in enabledReminders"
            :key="r.id"
            class="inline-flex items-center gap-1 rounded-full px-2 py-0.5 text-[11px] font-medium ring-1 ring-inset"
            :class="
              todo.isCompleted
                ? 'bg-slate-100 text-slate-400 ring-slate-200'
                : 'bg-indigo-50 text-indigo-700 ring-indigo-200/80'
            "
          >
            <Bell class="h-3 w-3" />
            {{ formatReminderLabel(r) }}
            <span v-if="todo.isCompleted">(Tạm dừng)</span>
          </span>
        </div>
      </div>
    </div>

    <div class="flex shrink-0 items-center gap-1">
      <template v-if="confirmingDelete">
        <button
          type="button"
          :disabled="busy"
          class="rounded-lg bg-rose-600 px-2.5 py-1 text-xs font-medium text-white transition hover:bg-rose-700"
          @click="emit('delete', todo.id)"
        >
          Xóa
        </button>
        <button
          type="button"
          class="rounded-lg border border-slate-200 px-2.5 py-1 text-xs font-medium text-slate-600 transition hover:bg-slate-100"
          @click="confirmingDelete = false"
        >
          Hủy
        </button>
      </template>
      <template v-else>
        <button
          type="button"
          :disabled="busy"
          class="rounded-lg p-1.5 text-slate-400 transition hover:bg-slate-100 hover:text-indigo-600"
          aria-label="Chỉnh sửa"
          @click="emit('edit', todo)"
        >
          <Pencil class="h-4 w-4" />
        </button>
        <button
          type="button"
          :disabled="busy"
          class="rounded-lg p-1.5 text-slate-400 transition hover:bg-rose-50 hover:text-rose-600"
          aria-label="Xóa"
          @click="confirmingDelete = true"
        >
          <Trash2 class="h-4 w-4" />
        </button>
      </template>
    </div>
  </article>
</template>
