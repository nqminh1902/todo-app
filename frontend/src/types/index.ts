export type TodoPriority = 'low' | 'medium' | 'high'
export type TodoStatusFilter = 'all' | 'active' | 'completed'

export interface User {
  id: string
  email: string
  fullName: string
  createdAt: string
}

export interface AuthResponse {
  accessToken: string
  expiresAt: string
  user: User
}

export interface LoginPayload {
  email: string
  password: string
}

export interface RegisterPayload {
  email: string
  fullName: string
  password: string
}

export interface TodoItem {
  id: string
  title: string
  description: string | null
  isCompleted: boolean
  priority: TodoPriority
  dueDate: string | null
  createdAt: string
  updatedAt: string
}

export interface CreateTodoPayload {
  title: string
  description?: string | null
  priority: TodoPriority
  dueDate?: string | null
}

export interface UpdateTodoPayload extends CreateTodoPayload {
  isCompleted: boolean
}

export interface TodoQueryParams {
  status?: TodoStatusFilter
  priority?: TodoPriority | ''
  search?: string
}
