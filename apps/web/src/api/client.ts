import { getApiBase, getIdentityBase } from '../config'

const AUTH_CHANGED = 'wsp-auth-changed'

function authHeader(): HeadersInit {
  const token = localStorage.getItem('access_token')
  return token ? { Authorization: `Bearer ${token}` } : {}
}

function backendDownMessage(kind: 'api' | 'identity') {
  return kind === 'identity'
    ? 'Cannot reach the identity server. For local: start Identity (:5200). For publish: set identityBase / VITE_IDENTITY_BASE to your hosted API gateway.'
    : 'Cannot reach the API. For local: start API (:5100). For publish: set apiBase / VITE_API_BASE to your hosted API gateway.'
}

function sessionExpiredMessage() {
  const lang = (typeof localStorage !== 'undefined' && localStorage.getItem('locale')) || ''
  if (lang === 'tr' || (typeof navigator !== 'undefined' && navigator.language?.startsWith('tr'))) {
    return 'Oturumun süresi doldu. Lütfen yeniden giriş yap.'
  }
  return 'Your session expired. Please sign in again.'
}

function notifyAuthChanged() {
  if (typeof window !== 'undefined') {
    window.dispatchEvent(new CustomEvent(AUTH_CHANGED))
  }
}

async function parseJsonOrThrow(res: Response, kind: 'api' | 'identity') {
  const text = await res.text()
  if (!text) {
    if (!res.ok) {
      if (res.status === 401 || res.status === 403) throw new Error(sessionExpiredMessage())
      throw new Error(res.statusText || `HTTP ${res.status}`)
    }
    return undefined
  }
  try {
    return JSON.parse(text)
  } catch {
    throw new Error(
      `${backendDownMessage(kind)} (non-JSON ${res.status}). Relative /account and /connect only work via Vite proxy or a reverse proxy in front of Identity.`,
    )
  }
}

let refreshInFlight: Promise<boolean> | null = null

/** Exchange refresh_token for a new access_token. Clears session on failure. */
export async function refreshAccessToken(clientId = 'spa'): Promise<boolean> {
  const refresh = localStorage.getItem('refresh_token')
  if (!refresh) return false

  if (!refreshInFlight) {
    refreshInFlight = (async () => {
      try {
        const body = new URLSearchParams({
          grant_type: 'refresh_token',
          refresh_token: refresh,
          client_id: clientId,
        })
        const res = await fetch(`${getIdentityBase()}/connect/token`, {
          method: 'POST',
          headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
          body,
        })
        const data = await parseJsonOrThrow(res, 'identity').catch(() => null)
        if (!res.ok || !data?.access_token) {
          logout()
          notifyAuthChanged()
          return false
        }
        localStorage.setItem('access_token', data.access_token)
        if (data.refresh_token) localStorage.setItem('refresh_token', data.refresh_token)
        notifyAuthChanged()
        return true
      } catch {
        logout()
        notifyAuthChanged()
        return false
      } finally {
        refreshInFlight = null
      }
    })()
  }
  return refreshInFlight
}

type ApiInit = RequestInit & { __retried?: boolean; __clientId?: string }

export async function api<T>(path: string, init: ApiInit = {}): Promise<T> {
  let res: Response
  try {
    res = await fetch(`${getApiBase()}${path}`, {
      ...init,
      headers: {
        'Content-Type': 'application/json',
        ...authHeader(),
        ...(init.headers || {}),
      },
    })
  } catch {
    throw new Error(backendDownMessage('api'))
  }

  if (res.status === 401 && !init.__retried && localStorage.getItem('refresh_token')) {
    const ok = await refreshAccessToken(init.__clientId || 'spa')
    if (ok) {
      return api<T>(path, { ...init, __retried: true })
    }
    throw new Error(sessionExpiredMessage())
  }

  if (!res.ok) {
    if (res.status === 401 || res.status === 403) {
      throw new Error(sessionExpiredMessage())
    }
    const body = await parseJsonOrThrow(res, 'api').catch(() => ({}))
    throw new Error((body as any)?.message || res.statusText || `HTTP ${res.status}`)
  }
  if (res.status === 204) return undefined as T
  return (await parseJsonOrThrow(res, 'api')) as T
}

export async function identity<T>(path: string, init: ApiInit = {}): Promise<T> {
  let res: Response
  try {
    res = await fetch(`${getIdentityBase()}${path}`, {
      ...init,
      headers: {
        'Content-Type': 'application/json',
        ...authHeader(),
        ...(init.headers || {}),
      },
    })
  } catch {
    throw new Error(backendDownMessage('identity'))
  }

  if (res.status === 401 && !init.__retried && localStorage.getItem('refresh_token')) {
    const ok = await refreshAccessToken(init.__clientId || 'spa')
    if (ok) {
      return identity<T>(path, { ...init, __retried: true })
    }
    throw new Error(sessionExpiredMessage())
  }

  if (!res.ok) {
    if (res.status === 401 || res.status === 403) {
      throw new Error(sessionExpiredMessage())
    }
    const body = (await parseJsonOrThrow(res, 'identity').catch(() => ({}))) as any
    throw new Error(body.message || body.detail || res.statusText || `HTTP ${res.status}`)
  }
  return (await parseJsonOrThrow(res, 'identity')) as T
}

export async function login(email: string, password: string, captchaToken: string, clientId = 'spa') {
  const body = new URLSearchParams({
    grant_type: 'password',
    username: email,
    password,
    client_id: clientId,
    scope: 'openid email profile roles api offline_access',
    captcha_token: captchaToken,
  })
  let res: Response
  try {
    res = await fetch(`${getIdentityBase()}/connect/token`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
      body,
    })
  } catch {
    throw new Error(backendDownMessage('identity'))
  }
  const data = await parseJsonOrThrow(res, 'identity')
  if (!res.ok) {
    throw new Error(data?.error_description || data?.error || 'Login failed')
  }
  localStorage.setItem('access_token', data.access_token)
  if (data.refresh_token) localStorage.setItem('refresh_token', data.refresh_token)
  notifyAuthChanged()
  return data
}

export function logout() {
  localStorage.removeItem('access_token')
  localStorage.removeItem('refresh_token')
}

export { AUTH_CHANGED }
