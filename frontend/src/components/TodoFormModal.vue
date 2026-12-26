<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { X } from 'lucide-vue-next'
import ReminderBuilder, { type ReminderDraft } from './ReminderBuilder.vue'
import type {
  CreateTodoPayload,
  TodoItem,
  TodoPriority,
  TodoReminder,
  TodoReminderInput,
  UpdateTodoPayload,
} from '../types'
import { getBrowserTimeZone } from '../utils/webPush'

const PRESET_OFFSETS = new Set([0, 5, 15, 30, 60, 120, 1440])

const props = defineProps<{
  open: boolean
  todo?: TodoItem | null
  submitting?: boolean
  error?: string | null
}>()

const emit = defineEmits<{
  close: []
  submitCreate: [payload: CreateTodoPayload]
  submitUpdate: [id: string, payload: UpdateTodoPayload]
}>()

const title = ref('')
const description = ref('')
const priority = ref<TodoPriority>('medium')
const dueDate = ref('')
const dueTime = ref('')
const isCompleted = ref(false)
const reminders = ref<ReminderDraft[]>([])
const localError = ref<string | null>(null)

const isEditing = computed(() => Boolean(props.todo))

function toLocalDateAndTime(iso: string | null | undefined): { date: string; time: string } {
  if (!iso) return { date: '', time: '' }
  const date = new Date(iso)
  if (Number.isNaN(date.getTime())) return { date: '', time: '' }
  const y = date.getFullYear()
  const m = String(date.getMonth() + 1).padStart(2, '0')
  const d = String(date.getDate()).padStart(2, '0')
  const hh = String(date.getHours()).padStart(2, '0')
  const mm = String(date.getMinutes()).padStart(2, '0')
  return { date: `${y}-${m}-${d}`, time: `${hh}:${mm}` }
}

function buildUtcIsoFromLocal(dateStr: string, timeStr: string): string | null {
  if (!dateStr) return null
  const [yStr, mStr, dStr] = dateStr.split('-')
  const [hStr, minStr] = (timeStr || '17:00').split(':')
  const year = Number(yStr)
  const month = Number(mStr)
  const day = Number(dStr)
  const hours = Number(hStr ?? 17)
  const minutes = Number(minStr ?? 0)
  if (!year || !month || !day) return null
  const local = new Date(year, month - 1, day, hours, minutes, 0, 0)
  if (Number.isNaN(local.getTime())) return null
  return local.toISOString()
}

function toDraft(r: TodoReminder): ReminderDraft {
  const customParts = toLocalDateAndTime(r.customFireAt)
  const offset = r.offsetMinutes ?? 15
  return {
    uid: r.id,
    type: r.type,
    offsetMinutes: offset,
    isCustomOffset: r.type === 'before_due' && !PRESET_OFFSETS.has(offset),
    timeOfDay: r.timeOfDay ?? '09:00',
    daysOfWeek: r.daysOfWeek.length > 0 ? [...r.daysOfWeek] : [1, 2, 3, 4, 5],
    customDate: customParts.date,
    customTime: customParts.time || '17:00',
    timeZone: r.timeZone || getBrowserTimeZone(),
    isEnabled: r.isEnabled,
  }
}

watch(
  () => dueDate.value,
  (nextDate, prevDate) => {
    if (nextDate && !prevDate && !dueTime.value) {
      dueTime.value = '17:00'
    } else if (!nextDate) {
      dueTime.value = ''
    }
  },
)

watch(
  () => [props.open, props.todo],
  () => {
    if (!props.open) return
    localError.value = null
    if (props.todo) {
      title.value = props.todo.title
      description.value = props.todo.description ?? ''
      priority.value = props.todo.priority
      const dueParts = toLocalDateAndTime(props.todo.dueDate)
      dueDate.value = dueParts.date
      dueTime.value = dueParts.time
      isCompleted.value = props.todo.isCompleted
      reminders.value = (props.todo.reminders ?? []).map(toDraft)
    } else {
      title.value = ''
      description.value = ''
      priority.value = 'medium'
      dueDate.value = ''
      dueTime.value = ''
      isCompleted.value = false
      reminders.value = []
    }
  },
  { immediate: true },
)

function buildReminderPayloads(): { payloads: TodoReminderInput[] | null; error: string | null } {
  const result: TodoReminderInput[] = []
  const tz = getBrowserTimeZone()

  for (const r of reminders.value) {
    if (r.type === 'before_due') {
      if (!dueDate.value) {
        return {
          payloads: null,
          error: 'Lịch nhắc "Trước hạn" yêu cầu chọn Ngày & Giờ hạn hoàn thành.',
        }
      }
      result.push({
        type: 'before_due',
        offsetMinutes: Math.max(0, Math.floor(r.offsetMinutes)),
        timeZone: r.timeZone || tz,
        isEnabled: r.isEnabled,
      })
    } else if (r.type === 'daily') {
      if (!r.timeOfDay) {
        return { payloads: null, error: 'Vui lòng chọn khung giờ cho lịch nhắc mỗi ngày.' }
      }
      result.push({
        type: 'daily',
        timeOfDay: r.timeOfDay,
        timeZone: r.timeZone || tz,
        isEnabled: r.isEnabled,
      })
    } else if (r.type === 'weekly') {
      if (r.daysOfWeek.length === 0) {
        return { payloads: null, error: 'Lịch nhắc theo thứ cần chọn ít nhất 1 ngày trong tuần.' }
      }
      if (!r.timeOfDay) {
        return { payloads: null, error: 'Vui lòng chọn khung giờ cho lịch nhắc theo thứ.' }
      }
      result.push({
        type: 'weekly',
        timeOfDay: r.timeOfDay,
        daysOfWeek: [...r.daysOfWeek],
        timeZone: r.timeZone || tz,
        isEnabled: r.isEnabled,
      })
    } else {
      const fireIso = buildUtcIsoFromLocal(r.customDate, r.customTime)
      if (!fireIso) {
        return { payloads: null, error: 'Vui lòng chọn đầy đủ ngày & giờ cho lịch nhắc cụ thể.' }
      }
      result.push({
        type: 'custom_datetime',
        customFireAt: fireIso,
        timeZone: r.timeZone || tz,
        isEnabled: r.isEnabled,
      })
    }
  }

  return { payloads: result, error: null }
}

function handleSubmit() {
  localError.value = null
  const trimmedTitle = title.value.trim()
  if (!trimmedTitle) {
    localError.value = 'Vui lòng nhập tiêu đề công việc.'
    return
  }

  const { payloads: reminderPayloads, error: reminderErr } = buildReminderPayloads()
  if (reminderErr || !reminderPayloads) {
    localError.value = reminderErr
    return
  }

  const dueIso = buildUtcIsoFromLocal(dueDate.value, dueTime.value || '17:00')
  const base: CreateTodoPayload = {
    title: trimmedTitle,
    description: description.value.trim() || null,
    priority: priority.value,
    dueDate: dueIso,
    reminders: reminderPayloads,
  }

  if (props.todo) {
    emit('submitUpdate', props.todo.id, { ...base, isCompleted: isCompleted.value })
  } else {
    emit('submitCreate', base)
  }
}
</script>

<template>
  <Teleport to="body">
    <div
      v-if="open"
      class="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4 backdrop-blur-[2px]"
      @click.self="emit('close')"
    >
      <div
        class="flex max-h-[92vh] w-full max-w-xl flex-col rounded-2xl border border-slate-200 bg-white shadow-xl"
        role="dialog"
        aria-modal="true"
      >
        <div class="flex shrink-0 items-center justify-between border-b border-slate-100 px-6 py-4">
          <h2 class="text-lg font-semibold text-slate-900">
            {{ isEditing ? 'Chỉnh sửa công việc' : 'Thêm công việc mới' }}
          </h2>
          <button
            type="button"
            class="rounded-lg p-1.5 text-slate-400 transition hover:bg-slate-100 hover:text-slate-600"
            aria-label="Đóng"
            @click="emit('close')"
          >
            <X class="h-5 w-5" />
          </button>
        </div>

        <form class="space-y-4 overflow-y-auto px-6 py-5" @submit.prevent="handleSubmit">
          <div
            v-if="localError || error"
            class="rounded-xl border border-rose-200 bg-rose-50 px-3.5 py-2.5 text-sm text-rose-700"
          >
            {{ localError || error }}
          </div>

          <div>
            <label for="todo-title" class="mb-1.5 block text-sm font-medium text-slate-700">
              Tiêu đề <span class="text-rose-500">*</span>
            </label>
            <input
              id="todo-title"
              v-model="title"
              type="text"
              maxlength="200"
              placeholder="Ví dụ: Họp tổng kết tuần lúc 5:00 PM"
              class="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm text-slate-900 outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-500/20"
            />
          </div>

          <div>
            <label for="todo-desc" class="mb-1.5 block text-sm font-medium text-slate-700">
              Mô tả
            </label>
            <textarea
              id="todo-desc"
              v-model="description"
              rows="2"
              maxlength="2000"
              placeholder="Ghi chú thêm chi tiết (không bắt buộc)..."
              class="w-full resize-none rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm text-slate-900 outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-500/20"
            />
          </div>

          <div class="grid grid-cols-1 gap-4 sm:grid-cols-3">
            <div>
              <label for="todo-priority" class="mb-1.5 block text-sm font-medium text-slate-700">
                Mức ưu tiên
              </label>
              <select
                id="todo-priority"
                v-model="priority"
                class="w-full rounded-xl border border-slate-300 bg-white px-3 py-2.5 text-sm text-slate-900 outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-500/20"
              >
                <option value="low">Thấp</option>
                <option value="medium">Trung bình</option>
                <option value="high">Cao</option>
              </select>
            </div>

            <div>
              <label for="todo-due-date" class="mb-1.5 block text-sm font-medium text-slate-700">
                Ngày hết hạn
              </label>
              <input
                id="todo-due-date"
                v-model="dueDate"
                type="date"
                class="w-full rounded-xl border border-slate-300 px-3 py-2.5 text-sm text-slate-900 outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-500/20"
              />
            </div>

            <div>
              <label for="todo-due-time" class="mb-1.5 block text-sm font-medium text-slate-700">
                Giờ hết hạn
              </label>
              <input
                id="todo-due-time"
                v-model="dueTime"
                type="time"
                :disabled="!dueDate"
                class="w-full rounded-xl border border-slate-300 px-3 py-2.5 text-sm text-slate-900 outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-500/20 disabled:bg-slate-100 disabled:text-slate-400"
              />
            </div>
          </div>

          <ReminderBuilder v-model="reminders" :has-due-date="Boolean(dueDate)" />

          <label v-if="isEditing" class="flex cursor-pointer items-center gap-2.5 pt-1 text-sm text-slate-700">
            <input
              v-model="isCompleted"
              type="checkbox"
              class="h-4 w-4 rounded border-slate-300 text-indigo-600 focus:ring-indigo-500"
            />
            Đánh dấu đã hoàn thành
          </label>

          <div class="flex items-center justify-end gap-2.5 border-t border-slate-100 pt-4">
            <button
              type="button"
              class="rounded-xl border border-slate-200 px-4 py-2 text-sm font-medium text-slate-700 transition hover:bg-slate-50"
              @click="emit('close')"
            >
              Hủy
            </button>
            <button
              type="submit"
              :disabled="submitting"
              class="rounded-xl bg-indigo-600 px-4 py-2 text-sm font-medium text-white shadow-sm transition hover:bg-indigo-700 disabled:cursor-not-allowed disabled:opacity-60"
            >
              {{ submitting ? 'Đang lưu...' : isEditing ? 'Lưu thay đổi' : 'Tạo công việc' }}
            </button>
          </div>
        </form>
      </div>
    </div>
  </Teleport>
</template>
