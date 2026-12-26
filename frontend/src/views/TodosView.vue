<script setup lang="ts">
import { nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import {
  AlertCircle,
  CheckSquare,
  ClipboardList,
  LogOut,
  Plus,
  RefreshCw,
  Search,
  X,
} from 'lucide-vue-next'
import NotificationBell from '../components/NotificationBell.vue'
import TodoFormModal from '../components/TodoFormModal.vue'
import TodoItemCard from '../components/TodoItemCard.vue'
import { useAuthStore } from '../stores/auth'
import { useNotificationsStore } from '../stores/notifications'
import { useTodosStore } from '../stores/todos'
import type { CreateTodoPayload, TodoItem, TodoStatusFilter, UpdateTodoPayload } from '../types'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const todos = useTodosStore()
const notifications = useNotificationsStore()

const modalOpen = ref(false)
const editingTodo = ref<TodoItem | null>(null)
const modalSubmitting = ref(false)
const modalError = ref<string | null>(null)
const highlightedTodoId = ref<string | null>(null)

let searchTimer: ReturnType<typeof setTimeout> | null = null
let highlightTimer: ReturnType<typeof setTimeout> | null = null

async function focusAndHighlightTodo(todoId: string) {
  highlightedTodoId.value = todoId
  if (highlightTimer) clearTimeout(highlightTimer)
  highlightTimer = setTimeout(() => {
    highlightedTodoId.value = null
  }, 3500)

  await nextTick()
  const el = document.getElementById(`todo-${todoId}`)
  if (el) {
    el.scrollIntoView({ behavior: 'smooth', block: 'center' })
  }
}

onMounted(async () => {
  await todos.fetchTodos()
  void notifications.init()

  const highlightParam = typeof route.query.highlight === 'string' ? route.query.highlight : null
  if (highlightParam) {
    void focusAndHighlightTodo(highlightParam)
  }
})

onBeforeUnmount(() => {
  notifications.stopPolling()
  if (searchTimer) clearTimeout(searchTimer)
  if (highlightTimer) clearTimeout(highlightTimer)
})

watch(
  () => route.query.highlight,
  (val) => {
    if (typeof val === 'string' && val) {
      void focusAndHighlightTodo(val)
    }
  },
)

watch(
  () => auth.isAuthenticated,
  (isAuth) => {
    if (!isAuth) {
      todos.clear()
      notifications.clear()
      router.push({ name: 'login' })
    }
  },
)

watch(
  () => [todos.statusFilter, todos.priorityFilter],
  () => {
    todos.fetchTodos()
  },
)

watch(
  () => todos.searchQuery,
  () => {
    if (searchTimer) clearTimeout(searchTimer)
    searchTimer = setTimeout(() => {
      todos.fetchTodos()
    }, 250)
  },
)

function openCreateModal() {
  editingTodo.value = null
  modalError.value = null
  modalOpen.value = true
}

function openEditModal(todo: TodoItem) {
  editingTodo.value = todo
  modalError.value = null
  modalOpen.value = true
}

function closeModal() {
  modalOpen.value = false
  editingTodo.value = null
  modalError.value = null
}

async function handleCreate(payload: CreateTodoPayload) {
  modalSubmitting.value = true
  modalError.value = null
  try {
    await todos.createTodo(payload)
    closeModal()
  } catch (err) {
    modalError.value = err instanceof Error ? err.message : 'Không thể tạo công việc.'
  } finally {
    modalSubmitting.value = false
  }
}

async function handleUpdate(id: string, payload: UpdateTodoPayload) {
  modalSubmitting.value = true
  modalError.value = null
  try {
    await todos.updateTodo(id, payload)
    closeModal()
  } catch (err) {
    modalError.value = err instanceof Error ? err.message : 'Không thể cập nhật công việc.'
  } finally {
    modalSubmitting.value = false
  }
}

function handleClearFilters() {
  todos.resetFilters()
  todos.fetchTodos()
}

async function handleLogout() {
  await notifications.disablePush(true)
  notifications.clear()
  todos.clear()
  auth.logout()
  await router.push({ name: 'login' })
}

const statusTabs: { value: TodoStatusFilter; label: string }[] = [
  { value: 'all', label: 'Tất cả' },
  { value: 'active', label: 'Đang làm' },
  { value: 'completed', label: 'Hoàn thành' },
]
</script>

<template>
  <div class="min-h-screen bg-slate-50">
    <!-- Top Bar -->
    <header class="sticky top-0 z-20 border-b border-slate-200 bg-white/90 backdrop-blur">
      <div class="mx-auto flex max-w-4xl items-center justify-between gap-4 px-4 py-3.5 sm:px-6">
        <div class="flex items-center gap-2.5">
          <div class="flex h-9 w-9 items-center justify-center rounded-xl bg-indigo-600 text-white shadow-xs">
            <CheckSquare class="h-5 w-5" />
          </div>
          <div>
            <div class="text-base font-bold leading-tight text-slate-900">TodoFlow</div>
            <div class="text-xs text-slate-500">Xin chào, {{ auth.user?.fullName }}</div>
          </div>
        </div>

        <div class="flex items-center gap-2">
          <NotificationBell @select-todo="focusAndHighlightTodo" />

          <button
            type="button"
            class="inline-flex items-center gap-1.5 rounded-xl border border-slate-200 px-3 py-1.5 text-sm font-medium text-slate-700 transition hover:bg-slate-50"
            @click="handleLogout"
          >
            <LogOut class="h-4 w-4" />
            <span class="hidden sm:inline">Đăng xuất</span>
          </button>
        </div>
      </div>
    </header>

    <main class="mx-auto max-w-4xl px-4 py-6 sm:px-6 sm:py-8">
      <!-- Stats & Add CTA -->
      <section class="mb-6 flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div class="grid grid-cols-3 gap-2.5 sm:gap-3">
          <div class="rounded-2xl border border-slate-200 bg-white px-4 py-3">
            <div class="text-xs font-medium text-slate-500">Tổng cộng</div>
            <div class="mt-0.5 text-2xl font-bold text-slate-900">{{ todos.counts.total }}</div>
          </div>
          <div class="rounded-2xl border border-indigo-100 bg-indigo-50/70 px-4 py-3">
            <div class="text-xs font-medium text-indigo-700">Đang làm</div>
            <div class="mt-0.5 text-2xl font-bold text-indigo-700">{{ todos.counts.active }}</div>
          </div>
          <div class="rounded-2xl border border-emerald-100 bg-emerald-50/70 px-4 py-3">
            <div class="text-xs font-medium text-emerald-700">Hoàn thành</div>
            <div class="mt-0.5 text-2xl font-bold text-emerald-700">{{ todos.counts.completed }}</div>
          </div>
        </div>

        <button
          type="button"
          class="inline-flex shrink-0 items-center justify-center gap-2 rounded-xl bg-indigo-600 px-4 py-3 text-sm font-semibold text-white shadow-sm transition hover:bg-indigo-700"
          @click="openCreateModal"
        >
          <Plus class="h-4 w-4 stroke-[2.5]" />
          Thêm công việc
        </button>
      </section>

      <!-- Filters -->
      <section class="mb-5 flex flex-col gap-3 rounded-2xl border border-slate-200 bg-white p-3 sm:flex-row sm:items-center">
        <div class="inline-flex rounded-xl bg-slate-100 p-1">
          <button
            v-for="tab in statusTabs"
            :key="tab.value"
            type="button"
            class="rounded-lg px-3 py-1.5 text-xs font-semibold transition sm:text-sm"
            :class="
              todos.statusFilter === tab.value
                ? 'bg-white text-slate-900 shadow-xs'
                : 'text-slate-600 hover:text-slate-900'
            "
            @click="todos.statusFilter = tab.value"
          >
            {{ tab.label }}
          </button>
        </div>

        <div class="flex flex-1 flex-col gap-2 sm:flex-row sm:items-center">
          <div class="relative flex-1">
            <Search class="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
            <input
              v-model="todos.searchQuery"
              type="text"
              placeholder="Tìm theo tiêu đề hoặc mô tả..."
              class="w-full rounded-xl border border-slate-200 bg-slate-50 py-2 pl-9 pr-8 text-sm outline-none transition focus:border-indigo-500 focus:bg-white focus:ring-2 focus:ring-indigo-500/20"
            />
            <button
              v-if="todos.searchQuery"
              type="button"
              class="absolute right-2.5 top-1/2 -translate-y-1/2 text-slate-400 hover:text-slate-600"
              aria-label="Xóa từ khóa"
              @click="todos.searchQuery = ''"
            >
              <X class="h-4 w-4" />
            </button>
          </div>

          <select
            v-model="todos.priorityFilter"
            class="rounded-xl border border-slate-200 bg-slate-50 px-3 py-2 text-sm text-slate-700 outline-none transition focus:border-indigo-500 focus:bg-white focus:ring-2 focus:ring-indigo-500/20"
          >
            <option value="">Mọi ưu tiên</option>
            <option value="high">Ưu tiên cao</option>
            <option value="medium">Ưu tiên trung bình</option>
            <option value="low">Ưu tiên thấp</option>
          </select>
        </div>
      </section>

      <!-- Error State -->
      <div
        v-if="todos.error"
        class="mb-4 flex items-center justify-between gap-3 rounded-2xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700"
      >
        <div class="flex items-center gap-2">
          <AlertCircle class="h-4 w-4 shrink-0" />
          <span>{{ todos.error }}</span>
        </div>
        <button
          type="button"
          class="inline-flex shrink-0 items-center gap-1 rounded-lg bg-white px-2.5 py-1 text-xs font-semibold text-rose-700 ring-1 ring-rose-200 transition hover:bg-rose-100"
          @click="todos.fetchTodos()"
        >
          <RefreshCw class="h-3.5 w-3.5" />
          Thử lại
        </button>
      </div>

      <!-- Loading Skeleton -->
      <div v-if="todos.loading && todos.items.length === 0" class="space-y-3">
        <div
          v-for="n in 3"
          :key="n"
          class="h-20 animate-pulse rounded-2xl border border-slate-200 bg-white p-4"
        >
          <div class="flex items-start gap-3.5">
            <div class="h-5 w-5 rounded-md bg-slate-200" />
            <div class="flex-1 space-y-2">
              <div class="h-4 w-2/5 rounded bg-slate-200" />
              <div class="h-3 w-3/5 rounded bg-slate-100" />
            </div>
          </div>
        </div>
      </div>

      <!-- Empty / No Results State -->
      <div
        v-else-if="!todos.loading && todos.items.length === 0"
        class="flex flex-col items-center justify-center rounded-2xl border border-dashed border-slate-300 bg-white px-6 py-14 text-center"
      >
        <div class="mb-3 flex h-12 w-12 items-center justify-center rounded-2xl bg-slate-100 text-slate-400">
          <ClipboardList class="h-6 w-6" />
        </div>
        <template v-if="todos.hasActiveFilters">
          <h2 class="text-base font-semibold text-slate-900">Không tìm thấy công việc phù hợp</h2>
          <p class="mt-1 text-sm text-slate-500">Thử đổi từ khóa hoặc xóa bộ lọc hiện tại.</p>
          <button
            type="button"
            class="mt-4 rounded-xl border border-slate-200 px-4 py-2 text-sm font-medium text-slate-700 transition hover:bg-slate-50"
            @click="handleClearFilters"
          >
            Xóa bộ lọc
          </button>
        </template>
        <template v-else>
          <h2 class="text-base font-semibold text-slate-900">Chưa có công việc nào</h2>
          <p class="mt-1 text-sm text-slate-500">Tạo công việc đầu tiên để bắt đầu ngày làm việc gọn gàng hơn.</p>
          <button
            type="button"
            class="mt-4 inline-flex items-center gap-1.5 rounded-xl bg-indigo-600 px-4 py-2 text-sm font-semibold text-white transition hover:bg-indigo-700"
            @click="openCreateModal"
          >
            <Plus class="h-4 w-4" />
            Thêm công việc đầu tiên
          </button>
        </template>
      </div>

      <!-- Todo List -->
      <section v-else class="space-y-3">
        <TodoItemCard
          v-for="item in todos.items"
          :key="item.id"
          :todo="item"
          :busy="todos.mutatingId === item.id"
          :highlighted="highlightedTodoId === item.id"
          @toggle="todos.toggleTodo"
          @edit="openEditModal"
          @delete="todos.deleteTodo"
        />
      </section>
    </main>

    <TodoFormModal
      :open="modalOpen"
      :todo="editingTodo"
      :submitting="modalSubmitting"
      :error="modalError"
      @close="closeModal"
      @submit-create="handleCreate"
      @submit-update="handleUpdate"
    />
  </div>
</template>
