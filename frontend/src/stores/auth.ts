import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import { apiRequest, getStoredToken, setStoredToken, setUnauthorizedHandler } from '../api/client'
import type { AuthResponse, LoginPayload, RegisterPayload, User } from '../types'

export const useAuthStore = defineStore('auth', () => {
  const user = ref<User | null>(null)
  const token = ref<string | null>(getStoredToken())
  const initialized = ref(false)
  const loading = ref(false)

  const isAuthenticated = computed(() => Boolean(token.value && user.value))

  function applyAuth(auth: AuthResponse): void {
    token.value = auth.accessToken
    user.value = auth.user
    setStoredToken(auth.accessToken)
    initialized.value = true
  }

  function logout(): void {
    token.value = null
    user.value = null
    setStoredToken(null)
    initialized.value = true
  }

  async function fetchMe(): Promise<boolean> {
    if (!token.value) {
      initialized.value = true
      return false
    }
    try {
      user.value = await apiRequest<User>('/api/auth/me')
      initialized.value = true
      return true
    } catch {
      logout()
      return false
    }
  }

  async function login(payload: LoginPayload): Promise<void> {
    loading.value = true
    try {
      const auth = await apiRequest<AuthResponse>('/api/auth/login', {
        method: 'POST',
        body: JSON.stringify(payload),
        skipAuth: true,
      })
      applyAuth(auth)
    } finally {
      loading.value = false
    }
  }

  async function register(payload: RegisterPayload): Promise<void> {
    loading.value = true
    try {
      const auth = await apiRequest<AuthResponse>('/api/auth/register', {
        method: 'POST',
        body: JSON.stringify(payload),
        skipAuth: true,
      })
      applyAuth(auth)
    } finally {
      loading.value = false
    }
  }

  setUnauthorizedHandler(() => {
    logout()
  })

  return {
    user,
    token,
    initialized,
    loading,
    isAuthenticated,
    fetchMe,
    login,
    register,
    logout,
  }
})
