export type TodoPriority = 'low' | 'medium' | 'high'
export type TodoStatusFilter = 'all' | 'active' | 'completed'
export type ReminderType = 'before_due' | 'daily' | 'weekly' | 'custom_datetime'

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

export interface TodoReminder {
  id: string
  type: ReminderType
  offsetMinutes: number | null
  timeOfDay: string | null
  daysOfWeek: number[]
  customFireAt: string | null
  timeZone: string
  isEnabled: boolean
  nextFireAt: string | null
  lastFiredAt: string | null
}

export interface TodoReminderInput {
  type: ReminderType
  offsetMinutes?: number | null
  timeOfDay?: string | null
  daysOfWeek?: number[] | null
  customFireAt?: string | null
  timeZone?: string | null
  isEnabled?: boolean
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
  reminders: TodoReminder[]
}

export interface CreateTodoPayload {
  title: string
  description?: string | null
  priority: TodoPriority
  dueDate?: string | null
  reminders?: TodoReminderInput[]
}

export interface UpdateTodoPayload extends CreateTodoPayload {
  isCompleted: boolean
}

export interface TodoQueryParams {
  status?: TodoStatusFilter
  priority?: TodoPriority | ''
  search?: string
}

export interface VapidPublicKeyResponse {
  enabled: boolean
  publicKey: string | null
}

export interface PushStatusResponse {
  serverEnabled: boolean
  subscribedCount: number
}

export interface PushSubscriptionPayload {
  endpoint: string
  p256dh: string
  auth: string
}

export interface TestPushResponse {
  notificationId: string
  pushStatus: string
  sentCount: number
  failedCount: number
  expiredRemoved: number
  error: string | null
}

export interface NotificationLogItem {
  id: string
  todoId: string | null
  reminderId: string | null
  scheduledFor: string
  title: string
  body: string
  isRead: boolean
  pushStatus: string
  createdAt: string
  readAt: string | null
}

export interface NotificationListResponse {
  unreadCount: number
  items: NotificationLogItem[]
}
