<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { RouterLink, useRouter } from 'vue-router'
import { CheckSquare } from 'lucide-vue-next'
import { wakeBackend } from '../api/client'
import { useAuthStore } from '../stores/auth'

const router = useRouter()
const auth = useAuthStore()

const fullName = ref('')
const email = ref('')
const password = ref('')
const confirmPassword = ref('')
const error = ref<string | null>(null)

onMounted(wakeBackend)

async function handleSubmit() {
  error.value = null
  if (fullName.value.trim().length < 2) {
    error.value = 'Họ tên phải có ít nhất 2 ký tự.'
    return
  }
  if (password.value.length < 8) {
    error.value = 'Mật khẩu phải có ít nhất 8 ký tự.'
    return
  }
  if (password.value !== confirmPassword.value) {
    error.value = 'Mật khẩu xác nhận không khớp.'
    return
  }

  try {
    await auth.register({
      fullName: fullName.value.trim(),
      email: email.value.trim(),
      password: password.value,
    })
    await router.push({ name: 'todos' })
  } catch (err) {
    error.value = err instanceof Error ? err.message : 'Đăng ký thất bại.'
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
        <h1 class="text-2xl font-bold tracking-tight text-slate-900">Tạo tài khoản</h1>
        <p class="mt-1 text-sm text-slate-500">Bắt đầu sắp xếp công việc cùng TodoFlow</p>
      </div>

      <form class="space-y-4" @submit.prevent="handleSubmit">
        <div
          v-if="error"
          class="rounded-xl border border-rose-200 bg-rose-50 px-3.5 py-2.5 text-sm text-rose-700"
        >
          {{ error }}
        </div>

        <div>
          <label for="reg-name" class="mb-1.5 block text-sm font-medium text-slate-700">Họ và tên</label>
          <input
            id="reg-name"
            v-model="fullName"
            type="text"
            autocomplete="name"
            required
            placeholder="Nguyễn Quang Minh"
            class="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-500/20"
          />
        </div>

        <div>
          <label for="reg-email" class="mb-1.5 block text-sm font-medium text-slate-700">Email</label>
          <input
            id="reg-email"
            v-model="email"
            type="email"
            autocomplete="email"
            required
            placeholder="ban@example.com"
            class="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-500/20"
          />
        </div>

        <div>
          <label for="reg-password" class="mb-1.5 block text-sm font-medium text-slate-700">
            Mật khẩu <span class="text-xs font-normal text-slate-400">(tối thiểu 8 ký tự)</span>
          </label>
          <input
            id="reg-password"
            v-model="password"
            type="password"
            autocomplete="new-password"
            required
            minlength="8"
            placeholder="••••••••"
            class="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-500/20"
          />
        </div>

        <div>
          <label for="reg-confirm" class="mb-1.5 block text-sm font-medium text-slate-700">Xác nhận mật khẩu</label>
          <input
            id="reg-confirm"
            v-model="confirmPassword"
            type="password"
            autocomplete="new-password"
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
          {{ auth.loading ? 'Đang tạo tài khoản...' : 'Đăng ký' }}
        </button>
      </form>

      <p class="mt-6 text-center text-sm text-slate-600">
        Đã có tài khoản?
        <RouterLink to="/login" class="font-semibold text-indigo-600 hover:text-indigo-700">
          Đăng nhập
        </RouterLink>
      </p>
    </div>
  </main>
</template>
