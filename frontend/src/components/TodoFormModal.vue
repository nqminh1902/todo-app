<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { X } from 'lucide-vue-next'
import type { CreateTodoPayload, TodoItem, TodoPriority, UpdateTodoPayload } from '../types'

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
const isCompleted = ref(false)
const localError = ref<string | null>(null)

const isEditing = computed(() => Boolean(props.todo))

function toDateInputValue(iso: string | null | undefined): string {
  if (!iso) return ''
  const date = new Date(iso)
  if (Number.isNaN(date.getTime())) return ''
  const y = date.getFullYear()
  const m = String(date.getMonth() + 1).padStart(2, '0')
  const d = String(date.getDate()).padStart(2, '0')
  return `${y}-${m}-${d}`
}

watch(
  () => [props.open, props.todo],
  () => {
    if (!props.open) return
    localError.value = null
    if (props.todo) {
      title.value = props.todo.title
      description.value = props.todo.description ?? ''
      priority.value = props.todo.priority
      dueDate.value = toDateInputValue(props.todo.dueDate)
      isCompleted.value = props.todo.isCompleted
    } else {
      title.value = ''
      description.value = ''
      priority.value = 'medium'
      dueDate.value = ''
      isCompleted.value = false
    }
  },
  { immediate: true },
)

function handleSubmit() {
  localError.value = null
  const trimmedTitle = title.value.trim()
  if (!trimmedTitle) {
    localError.value = 'Vui lòng nhập tiêu đề công việc.'
    return
  }

  const dueIso = dueDate.value ? new Date(`${dueDate.value}T23:59:59Z`).toISOString() : null
  const base: CreateTodoPayload = {
    title: trimmedTitle,
    description: description.value.trim() || null,
    priority: priority.value,
    dueDate: dueIso,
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
        class="w-full max-w-lg rounded-2xl border border-slate-200 bg-white shadow-xl"
        role="dialog"
        aria-modal="true"
      >
        <div class="flex items-center justify-between border-b border-slate-100 px-6 py-4">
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

        <form class="space-y-4 px-6 py-5" @submit.prevent="handleSubmit">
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
              placeholder="Ví dụ: Hoàn thành deploy backend lên Render"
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
              rows="3"
              maxlength="2000"
              placeholder="Ghi chú thêm chi tiết (không bắt buộc)..."
              class="w-full resize-none rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm text-slate-900 outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-500/20"
            />
          </div>

          <div class="grid grid-cols-1 gap-4 sm:grid-cols-2">
            <div>
              <label for="todo-priority" class="mb-1.5 block text-sm font-medium text-slate-700">
                Mức ưu tiên
              </label>
              <select
                id="todo-priority"
                v-model="priority"
                class="w-full rounded-xl border border-slate-300 bg-white px-3.5 py-2.5 text-sm text-slate-900 outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-500/20"
              >
                <option value="low">Thấp</option>
                <option value="medium">Trung bình</option>
                <option value="high">Cao</option>
              </select>
            </div>

            <div>
              <label for="todo-due" class="mb-1.5 block text-sm font-medium text-slate-700">
                Hạn hoàn thành
              </label>
              <input
                id="todo-due"
                v-model="dueDate"
                type="date"
                class="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm text-slate-900 outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-500/20"
              />
            </div>
          </div>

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
