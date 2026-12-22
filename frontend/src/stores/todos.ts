import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import { apiRequest } from '../api/client'
import type {
  CreateTodoPayload,
  TodoItem,
  TodoPriority,
  TodoStatusFilter,
  UpdateTodoPayload,
} from '../types'

export const useTodosStore = defineStore('todos', () => {
  const items = ref<TodoItem[]>([])
  const allItems = ref<TodoItem[]>([])
  const loading = ref(false)
  const mutatingId = ref<string | null>(null)
  const error = ref<string | null>(null)

  const statusFilter = ref<TodoStatusFilter>('all')
  const priorityFilter = ref<TodoPriority | ''>('')
  const searchQuery = ref('')

  const counts = computed(() => {
    const total = allItems.value.length
    const completed = allItems.value.filter((t) => t.isCompleted).length
    const active = total - completed
    return { total, active, completed }
  })

  const hasActiveFilters = computed(
    () =>
      statusFilter.value !== 'all' ||
      priorityFilter.value !== '' ||
      searchQuery.value.trim().length > 0,
  )

  function buildQueryString(): string {
    const params = new URLSearchParams()
    if (statusFilter.value !== 'all') params.set('status', statusFilter.value)
    if (priorityFilter.value) params.set('priority', priorityFilter.value)
    if (searchQuery.value.trim()) params.set('search', searchQuery.value.trim())
    const qs = params.toString()
    return qs ? `?${qs}` : ''
  }

  async function fetchTodos(): Promise<void> {
    loading.value = true
    error.value = null
    try {
      const [filtered, full] = await Promise.all([
        apiRequest<TodoItem[]>(`/api/todos${buildQueryString()}`),
        hasActiveFilters.value ? apiRequest<TodoItem[]>('/api/todos') : Promise.resolve(null),
      ])
      items.value = filtered
      allItems.value = full ?? filtered
    } catch (err) {
      error.value = err instanceof Error ? err.message : 'Không thể tải danh sách công việc.'
    } finally {
      loading.value = false
    }
  }

  async function createTodo(payload: CreateTodoPayload): Promise<TodoItem> {
    error.value = null
    const created = await apiRequest<TodoItem>('/api/todos', {
      method: 'POST',
      body: JSON.stringify(payload),
    })
    await fetchTodos()
    return created
  }

  async function updateTodo(id: string, payload: UpdateTodoPayload): Promise<TodoItem> {
    error.value = null
    mutatingId.value = id
    try {
      const updated = await apiRequest<TodoItem>(`/api/todos/${id}`, {
        method: 'PUT',
        body: JSON.stringify(payload),
      })
      await fetchTodos()
      return updated
    } finally {
      mutatingId.value = null
    }
  }

  async function toggleTodo(id: string): Promise<void> {
    error.value = null
    mutatingId.value = id
    try {
      await apiRequest<TodoItem>(`/api/todos/${id}/toggle`, {
        method: 'PATCH',
      })
      await fetchTodos()
    } catch (err) {
      error.value = err instanceof Error ? err.message : 'Không thể cập nhật trạng thái.'
    } finally {
      mutatingId.value = null
    }
  }

  async function deleteTodo(id: string): Promise<void> {
    error.value = null
    mutatingId.value = id
    try {
      await apiRequest<void>(`/api/todos/${id}`, {
        method: 'DELETE',
      })
      await fetchTodos()
    } catch (err) {
      error.value = err instanceof Error ? err.message : 'Không thể xóa công việc.'
    } finally {
      mutatingId.value = null
    }
  }

  function resetFilters(): void {
    statusFilter.value = 'all'
    priorityFilter.value = ''
    searchQuery.value = ''
  }

  function clear(): void {
    items.value = []
    allItems.value = []
    error.value = null
    resetFilters()
  }

  return {
    items,
    allItems,
    loading,
    mutatingId,
    error,
    statusFilter,
    priorityFilter,
    searchQuery,
    counts,
    hasActiveFilters,
    fetchTodos,
    createTodo,
    updateTodo,
    toggleTodo,
    deleteTodo,
    resetFilters,
    clear,
  }
})
