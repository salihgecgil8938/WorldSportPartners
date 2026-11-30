import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { identity, login as apiLogin, logout as apiLogout } from '../api/client'

export const useAuthStore = defineStore('auth', () => {
  const token = ref(localStorage.getItem('access_token'))
  const email = ref<string | null>(null)
  const roles = ref<string[]>([])

  const isAuthenticated = computed(() => !!token.value)

  async function refreshMe() {
    if (!token.value) return
    try {
      const me = await identity<{ email: string; roles: string[] }>('/account/me')
      email.value = me.email
      roles.value = me.roles || []
    } catch {
      apiLogout()
      token.value = null
    }
  }

  async function login(userEmail: string, password: string) {
    await apiLogin(userEmail, password, 'spa')
    token.value = localStorage.getItem('access_token')
    await refreshMe()
  }

  function logout() {
    apiLogout()
    token.value = null
    email.value = null
    roles.value = []
  }

  return { token, email, roles, isAuthenticated, login, logout, refreshMe }
})
