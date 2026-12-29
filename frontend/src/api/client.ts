const TOKEN_STORAGE_KEY = 'todoflow_access_token'
const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '')

export class ApiError extends Error {
  status: number

  constructor(message: string, status: number) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

export function getStoredToken(): string | null {
  return localStorage.getItem(TOKEN_STORAGE_KEY)
}

export function setStoredToken(token: string | null): void {
  if (token) {
    localStorage.setItem(TOKEN_STORAGE_KEY, token)
  } else {
    localStorage.removeItem(TOKEN_STORAGE_KEY)
  }
}

type UnauthorizedHandler = () => void
let onUnauthorized: UnauthorizedHandler | null = null

export function setUnauthorizedHandler(handler: UnauthorizedHandler): void {
  onUnauthorized = handler
}

interface RequestOptions extends RequestInit {
  skipAuth?: boolean
}

async function parseErrorMessage(response: Response): Promise<string> {
  try {
    const data = await response.json()
    if (typeof data?.detail === 'string' && data.detail.trim()) return data.detail
    if (typeof data?.title === 'string' && data.title.trim()) {
      if (data?.errors && typeof data.errors === 'object') {
        const firstFieldErrors = Object.values(data.errors).flat()
        if (typeof firstFieldErrors[0] === 'string') return firstFieldErrors[0]
      }
      return data.title
    }
    if (typeof data?.message === 'string' && data.message.trim()) return data.message
  } catch {
    // Fallback to HTTP status text
  }
  return `Yêu cầu thất bại (mã lỗi ${response.status}).`
}

/** Wakes a sleeping free-tier backend while the user is still typing. Failures are irrelevant. */
export function wakeBackend(): void {
  void fetch(`${API_BASE_URL}/health`).catch(() => {})
}

export async function apiRequest<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const { skipAuth = false, headers: customHeaders, ...rest } = options
  const headers = new Headers(customHeaders)

  if (!headers.has('Content-Type') && rest.body !== undefined) {
    headers.set('Content-Type', 'application/json')
  }

  if (!skipAuth) {
    const token = getStoredToken()
    if (token) {
      headers.set('Authorization', `Bearer ${token}`)
    }
  }

  const response = await fetch(`${API_BASE_URL}${path}`, {
    ...rest,
    headers,
  })

  if (response.status === 401 && !skipAuth && onUnauthorized) {
    onUnauthorized()
  }

  if (!response.ok) {
    const message = await parseErrorMessage(response)
    throw new ApiError(message, response.status)
  }

  if (response.status === 204) {
    return undefined as T
  }

  return response.json() as Promise<T>
}
