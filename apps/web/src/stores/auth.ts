import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { identity, login as apiLogin, logout as apiLogout } from '../api/client'

function readJwtPayload(token: string): Record<string, unknown> | null {
  try {
    const part = token.split('.')[1]
    if (!part) return null
    const json = atob(part.replace(/-/g, '+').replace(/_/g, '/'))
    return JSON.parse(json)
  } catch {
    return null
  }
}

export const useAuthStore = defineStore('auth', () => {
  const token = ref(localStorage.getItem('access_token'))
  const email = ref<string | null>(null)
  const roles = ref<string[]>([])

  const isAuthenticated = computed(() => !!token.value)

  function applyTokenClaims(accessToken: string) {
    const payload = readJwtPayload(accessToken)
    if (!payload) return
    email.value = (payload.email as string) || (payload.name as string) || null
    const role = payload.role
    if (Array.isArray(role)) roles.value = role.map(String)
    else if (typeof role === 'string') roles.value = [role]
    else roles.value = []
  }

  async function refreshMe() {
    if (!token.value) return
    applyTokenClaims(token.value)
    try {
      const me = await identity<{ email: string; roles: string[] }>('/account/me')
      email.value = me.email
      roles.value = me.roles || []
    } catch {
      // Keep session from JWT claims if /account/me is temporarily unavailable.
      if (!email.value) {
        apiLogout()
        token.value = null
      }
    }
  }

  async function login(userEmail: string, password: string, captchaToken: string) {
    await apiLogin(userEmail, password, captchaToken, 'spa')
    token.value = localStorage.getItem('access_token')
    if (token.value) applyTokenClaims(token.value)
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
