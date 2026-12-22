<script setup lang="ts">
import { computed, ref } from 'vue'
import { Calendar, Check, Pencil, Trash2 } from 'lucide-vue-next'
import type { TodoItem } from '../types'

const props = defineProps<{
  todo: TodoItem
  busy?: boolean
}>()

const emit = defineEmits<{
  toggle: [id: string]
  edit: [todo: TodoItem]
  delete: [id: string]
}>()

const confirmingDelete = ref(false)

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
  return date.toLocaleDateString('vi-VN', { day: '2-digit', month: '2-digit', year: 'numeric' })
})

const isOverdue = computed(() => {
  if (!props.todo.dueDate || props.todo.isCompleted) return false
  return new Date(props.todo.dueDate).getTime() < Date.now()
})
</script>

<template>
  <article
    class="group flex items-start gap-3.5 rounded-2xl border border-slate-200 bg-white p-4 shadow-xs transition hover:border-slate-300 hover:shadow-sm"
    :class="{ 'opacity-70': busy, 'bg-slate-50/70': todo.isCompleted }"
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

      <div v-if="formattedDueDate" class="mt-2.5 flex items-center gap-1.5 text-xs">
        <Calendar class="h-3.5 w-3.5" :class="isOverdue ? 'text-rose-500' : 'text-slate-400'" />
        <span :class="isOverdue ? 'font-medium text-rose-600' : 'text-slate-500'">
          Hạn: {{ formattedDueDate }}
          <span v-if="isOverdue">(Quá hạn)</span>
        </span>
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
