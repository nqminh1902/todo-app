<script setup lang="ts">
import { Bell, Clock, Plus, Trash2 } from 'lucide-vue-next'
import type { ReminderType } from '../types'
import { getBrowserTimeZone } from '../utils/webPush'

export interface ReminderDraft {
  uid: string
  type: ReminderType
  offsetMinutes: number
  isCustomOffset: boolean
  timeOfDay: string
  daysOfWeek: number[]
  customDate: string
  customTime: string
  timeZone: string
  isEnabled: boolean
}

const props = defineProps<{
  modelValue: ReminderDraft[]
  hasDueDate: boolean
}>()

const emit = defineEmits<{
  'update:modelValue': [value: ReminderDraft[]]
}>()

const MAX_REMINDERS = 10
const browserTimeZone = getBrowserTimeZone()

const presetOffsets = [
  { value: 0, label: 'Đúng giờ hạn (0 phút)' },
  { value: 5, label: 'Trước 5 phút' },
  { value: 15, label: 'Trước 15 phút' },
  { value: 30, label: 'Trước 30 phút' },
  { value: 60, label: 'Trước 1 giờ' },
  { value: 120, label: 'Trước 2 giờ' },
  { value: 1440, label: 'Trước 1 ngày' },
]

const weekDays = [
  { value: 1, label: 'T2' },
  { value: 2, label: 'T3' },
  { value: 3, label: 'T4' },
  { value: 4, label: 'T5' },
  { value: 5, label: 'T6' },
  { value: 6, label: 'T7' },
  { value: 0, label: 'CN' },
]

function getTodayDateString(): string {
  const now = new Date()
  const y = now.getFullYear()
  const m = String(now.getMonth() + 1).padStart(2, '0')
  const d = String(now.getDate()).padStart(2, '0')
  return `${y}-${m}-${d}`
}

function updateList(next: ReminderDraft[]) {
  emit('update:modelValue', next)
}

function addReminder() {
  if (props.modelValue.length >= MAX_REMINDERS) return

  const defaultType: ReminderType = props.hasDueDate ? 'before_due' : 'daily'
  const draft: ReminderDraft = {
    uid: `${Date.now()}-${Math.random().toString(36).slice(2, 7)}`,
    type: defaultType,
    offsetMinutes: 15,
    isCustomOffset: false,
    timeOfDay: '09:00',
    daysOfWeek: [1, 2, 3, 4, 5],
    customDate: getTodayDateString(),
    customTime: '17:00',
    timeZone: browserTimeZone,
    isEnabled: true,
  }

  updateList([...props.modelValue, draft])
}

function removeReminder(uid: string) {
  updateList(props.modelValue.filter((r) => r.uid !== uid))
}

function patchReminder(uid: string, patch: Partial<ReminderDraft>) {
  updateList(props.modelValue.map((r) => (r.uid === uid ? { ...r, ...patch } : r)))
}

function handleOffsetSelect(item: ReminderDraft, rawValue: string) {
  if (rawValue === 'custom') {
    patchReminder(item.uid, { isCustomOffset: true })
  } else {
    patchReminder(item.uid, {
      isCustomOffset: false,
      offsetMinutes: Number(rawValue) || 0,
    })
  }
}

function toggleWeekDay(item: ReminderDraft, day: number) {
  const exists = item.daysOfWeek.includes(day)
  const nextDays = exists
    ? item.daysOfWeek.filter((d) => d !== day)
    : [...item.daysOfWeek, day].sort((a, b) => a - b)
  patchReminder(item.uid, { daysOfWeek: nextDays })
}
</script>

<template>
  <div class="rounded-xl border border-slate-200 bg-slate-50/70 p-3.5">
    <div class="flex flex-wrap items-center justify-between gap-2">
      <div class="flex items-center gap-2">
        <Bell class="h-4 w-4 text-indigo-600" />
        <span class="text-sm font-semibold text-slate-800">Lịch nhắc nhở</span>
        <span class="rounded-full bg-slate-200/80 px-2 py-0.5 text-[11px] font-medium text-slate-600">
          {{ modelValue.length }}/{{ MAX_REMINDERS }}
        </span>
      </div>

      <button
        type="button"
        :disabled="modelValue.length >= MAX_REMINDERS"
        class="inline-flex items-center gap-1 rounded-lg bg-indigo-50 px-2.5 py-1.5 text-xs font-semibold text-indigo-700 ring-1 ring-inset ring-indigo-200 transition hover:bg-indigo-100 disabled:cursor-not-allowed disabled:opacity-50"
        @click="addReminder"
      >
        <Plus class="h-3.5 w-3.5" />
        Thêm lịch nhắc
      </button>
    </div>

    <p class="mt-1 flex items-center gap-1 text-[11px] text-slate-500">
      <Clock class="h-3 w-3" />
      Múi giờ tự động: <span class="font-medium text-slate-700">{{ browserTimeZone }}</span>
    </p>

    <div
      v-if="modelValue.length === 0"
      class="mt-3 rounded-lg border border-dashed border-slate-200 bg-white px-3 py-3 text-center text-xs text-slate-500"
    >
      Chưa có lịch nhắc. Bấm <strong>"Thêm lịch nhắc"</strong> để đặt nhắc trước hạn, mỗi ngày hoặc theo thứ & khung giờ.
    </div>

    <div v-else class="mt-3 space-y-2.5">
      <div
        v-for="item in modelValue"
        :key="item.uid"
        class="rounded-xl border border-slate-200 bg-white p-3 shadow-2xs"
        :class="{ 'opacity-60': !item.isEnabled }"
      >
        <div class="flex items-center justify-between gap-2">
          <select
            :value="item.type"
            class="rounded-lg border border-slate-300 bg-white px-2.5 py-1.5 text-xs font-medium text-slate-800 outline-none focus:border-indigo-500 focus:ring-2 focus:ring-indigo-500/20"
            @change="patchReminder(item.uid, { type: ($event.target as HTMLSelectElement).value as ReminderType })"
          >
            <option value="before_due">Trước hạn hoàn thành</option>
            <option value="daily">Mỗi ngày</option>
            <option value="weekly">Theo thứ & khung giờ</option>
            <option value="custom_datetime">Ngày & giờ cụ thể</option>
          </select>

          <div class="flex items-center gap-2">
            <label class="inline-flex cursor-pointer items-center gap-1.5 text-xs text-slate-600">
              <input
                :checked="item.isEnabled"
                type="checkbox"
                class="h-3.5 w-3.5 rounded border-slate-300 text-indigo-600 focus:ring-indigo-500"
                @change="patchReminder(item.uid, { isEnabled: ($event.target as HTMLInputElement).checked })"
              />
              Bật
            </label>
            <button
              type="button"
              class="rounded-lg p-1 text-slate-400 transition hover:bg-rose-50 hover:text-rose-600"
              aria-label="Xóa lịch nhắc"
              @click="removeReminder(item.uid)"
            >
              <Trash2 class="h-3.5 w-3.5" />
            </button>
          </div>
        </div>

        <!-- Before Due -->
        <div v-if="item.type === 'before_due'" class="mt-2.5 space-y-2">
          <div class="flex flex-wrap items-center gap-2">
            <select
              :value="item.isCustomOffset ? 'custom' : String(item.offsetMinutes)"
              class="flex-1 rounded-lg border border-slate-300 bg-white px-2.5 py-1.5 text-xs text-slate-800 outline-none focus:border-indigo-500"
              @change="handleOffsetSelect(item, ($event.target as HTMLSelectElement).value)"
            >
              <option v-for="preset in presetOffsets" :key="preset.value" :value="String(preset.value)">
                {{ preset.label }}
              </option>
              <option value="custom">Tùy chỉnh (nhập số phút)</option>
            </select>

            <div v-if="item.isCustomOffset" class="flex items-center gap-1.5">
              <input
                :value="item.offsetMinutes"
                type="number"
                min="0"
                max="43200"
                class="w-24 rounded-lg border border-slate-300 px-2.5 py-1.5 text-xs text-slate-800 outline-none focus:border-indigo-500"
                @input="
                  patchReminder(item.uid, {
                    offsetMinutes: Math.max(0, Number(($event.target as HTMLInputElement).value) || 0),
                  })
                "
              />
              <span class="text-xs text-slate-500">phút</span>
            </div>
          </div>

          <p v-if="!hasDueDate" class="text-[11px] font-medium text-amber-700">
            Lưu ý: Hãy chọn "Hạn hoàn thành" (ngày & giờ) ở phía trên để dùng lịch nhắc trước hạn.
          </p>
        </div>

        <!-- Daily -->
        <div v-else-if="item.type === 'daily'" class="mt-2.5 flex items-center gap-2">
          <span class="text-xs text-slate-600">Nhắc mỗi ngày lúc:</span>
          <input
            :value="item.timeOfDay"
            type="time"
            class="rounded-lg border border-slate-300 px-2.5 py-1.5 text-xs text-slate-800 outline-none focus:border-indigo-500"
            @input="patchReminder(item.uid, { timeOfDay: ($event.target as HTMLInputElement).value })"
          />
        </div>

        <!-- Weekly -->
        <div v-else-if="item.type === 'weekly'" class="mt-2.5 space-y-2">
          <div class="flex flex-wrap items-center gap-1.5">
            <button
              v-for="day in weekDays"
              :key="day.value"
              type="button"
              class="rounded-lg px-2.5 py-1 text-xs font-semibold transition"
              :class="
                item.daysOfWeek.includes(day.value)
                  ? 'bg-indigo-600 text-white shadow-2xs'
                  : 'border border-slate-200 bg-slate-50 text-slate-600 hover:bg-slate-100'
              "
              @click="toggleWeekDay(item, day.value)"
            >
              {{ day.label }}
            </button>
          </div>
          <div class="flex items-center gap-2">
            <span class="text-xs text-slate-600">Vào khung giờ:</span>
            <input
              :value="item.timeOfDay"
              type="time"
              class="rounded-lg border border-slate-300 px-2.5 py-1.5 text-xs text-slate-800 outline-none focus:border-indigo-500"
              @input="patchReminder(item.uid, { timeOfDay: ($event.target as HTMLInputElement).value })"
            />
          </div>
        </div>

        <!-- Custom Datetime -->
        <div v-else class="mt-2.5 flex flex-wrap items-center gap-2">
          <input
            :value="item.customDate"
            type="date"
            class="rounded-lg border border-slate-300 px-2.5 py-1.5 text-xs text-slate-800 outline-none focus:border-indigo-500"
            @input="patchReminder(item.uid, { customDate: ($event.target as HTMLInputElement).value })"
          />
          <input
            :value="item.customTime"
            type="time"
            class="rounded-lg border border-slate-300 px-2.5 py-1.5 text-xs text-slate-800 outline-none focus:border-indigo-500"
            @input="patchReminder(item.uid, { customTime: ($event.target as HTMLInputElement).value })"
          />
        </div>
      </div>
    </div>
  </div>
</template>
