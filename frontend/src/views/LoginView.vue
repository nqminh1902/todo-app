<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { RouterLink, useRouter } from 'vue-router'
import { CheckSquare } from 'lucide-vue-next'
import { wakeBackend } from '../api/client'
import { useAuthStore } from '../stores/auth'

const router = useRouter()
const auth = useAuthStore()

const email = ref('')
const password = ref('')
const error = ref<string | null>(null)

onMounted(wakeBackend)

async function handleSubmit() {
  error.value = null
  if (!email.value.trim() || !password.value) {
    error.value = 'Vui lòng nhập đầy đủ email và mật khẩu.'
    return
  }
  try {
    await auth.login({ email: email.value.trim(), password: password.value })
    await router.push({ name: 'todos' })
  } catch (err) {
    error.value = err instanceof Error ? err.message : 'Đăng nhập thất bại.'
  }
}
</script>

<template>
  <main class="flex min-h-screen items-center justify-center bg-gradient-to-br from-slate-50 via-indigo-50/40 to-slate-100 p-4">
    <div class="w-full max-w-md rounded-2xl border border-slate-200 bg-white p-8 shadow-sm">
      <div class="mb-6 flex flex-col items-center text-center">
        <div class="mb-3 flex h-12 w-12 items-center justify-center rounded-2xl bg-indigo-600 text-white shadow-sm">
          <CheckSquare class="h-6 w-6" />
        </div>
        <h1 class="text-2xl font-bold tracking-tight text-slate-900">TodoFlow</h1>
        <p class="mt-1 text-sm text-slate-500">Đăng nhập để quản lý công việc cá nhân của bạn</p>
      </div>

      <form class="space-y-4" @submit.prevent="handleSubmit">
        <div
          v-if="error"
          class="rounded-xl border border-rose-200 bg-rose-50 px-3.5 py-2.5 text-sm text-rose-700"
        >
          {{ error }}
        </div>

        <div>
          <label for="login-email" class="mb-1.5 block text-sm font-medium text-slate-700">Email</label>
          <input
            id="login-email"
            v-model="email"
            type="email"
            autocomplete="email"
            required
            placeholder="ban@example.com"
            class="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-500/20"
          />
        </div>

        <div>
          <label for="login-password" class="mb-1.5 block text-sm font-medium text-slate-700">Mật khẩu</label>
          <input
            id="login-password"
            v-model="password"
            type="password"
            autocomplete="current-password"
            required
            placeholder="••••••••"
            class="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-500/20"
          />
        </div>

        <button
          type="submit"
          :disabled="auth.loading"
          class="w-full rounded-xl bg-indigo-600 px-4 py-2.5 text-sm font-semibold text-white shadow-sm transition hover:bg-indigo-700 disabled:cursor-not-allowed disabled:opacity-60"
        >
          {{ auth.loading ? 'Đang đăng nhập...' : 'Đăng nhập' }}
        </button>
      </form>

      <p class="mt-6 text-center text-sm text-slate-600">
        Chưa có tài khoản?
        <RouterLink to="/register" class="font-semibold text-indigo-600 hover:text-indigo-700">
          Đăng ký ngay
        </RouterLink>
      </p>
    </div>
  </main>
</template>
