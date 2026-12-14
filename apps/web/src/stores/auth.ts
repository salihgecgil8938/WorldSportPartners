import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { AUTH_CHANGED, identity, login as apiLogin, logout as apiLogout } from '../api/client'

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

function tokenStillValid(accessToken: string | null): boolean {
  if (!accessToken) return false
  const payload = readJwtPayload(accessToken)
  if (!payload) return !!accessToken
  const exp = Number(payload.exp)
  if (!Number.isFinite(exp)) return true
  // Treat as expired 30s early so refresh can run before API 401s.
  return exp * 1000 > Date.now() + 30_000
}

export const useAuthStore = defineStore('auth', () => {
  const token = ref(localStorage.getItem('access_token'))
  const email = ref<string | null>(null)
  const roles = ref<string[]>([])

  const isAuthenticated = computed(() => !!token.value)

  function syncTokenFromStorage() {
    token.value = localStorage.getItem('access_token')
    if (token.value) applyTokenClaims(token.value)
    else {
      email.value = null
      roles.value = []
    }
  }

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
    syncTokenFromStorage()
    if (!token.value) return
    // Expired access token with refresh_token: identity()/api() will refresh on 401.
    if (!tokenStillValid(token.value) && !localStorage.getItem('refresh_token')) {
      logout()
      return
    }
    applyTokenClaims(token.value)
    try {
      const me = await identity<{ email: string; roles: string[] }>('/account/me')
      email.value = me.email
      roles.value = me.roles || []
      syncTokenFromStorage()
    } catch {
      // Keep session from JWT claims if /account/me is temporarily unavailable.
      if (!email.value || !localStorage.getItem('access_token')) {
        apiLogout()
        token.value = null
        email.value = null
        roles.value = []
      }
    }
  }

  async function login(userEmail: string, password: string, captchaToken: string) {
    await apiLogin(userEmail, password, captchaToken, 'spa')
    syncTokenFromStorage()
    await refreshMe()
  }

  function logout() {
    apiLogout()
    token.value = null
    email.value = null
    roles.value = []
  }

  if (typeof window !== 'undefined') {
    window.addEventListener(AUTH_CHANGED, () => syncTokenFromStorage())
  }

  return { token, email, roles, isAuthenticated, login, logout, refreshMe, syncTokenFromStorage }
})
