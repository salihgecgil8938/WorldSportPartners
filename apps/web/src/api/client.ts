const API_BASE = import.meta.env.VITE_API_BASE || ''
const IDENTITY_BASE = import.meta.env.VITE_IDENTITY_BASE || ''

function authHeader(): HeadersInit {
  const token = localStorage.getItem('access_token')
  return token ? { Authorization: `Bearer ${token}` } : {}
}

export async function api<T>(path: string, init: RequestInit = {}): Promise<T> {
  const res = await fetch(`${API_BASE}${path}`, {
    ...init,
    headers: {
      'Content-Type': 'application/json',
      ...authHeader(),
      ...(init.headers || {}),
    },
  })
  if (!res.ok) {
    const body = await res.json().catch(() => ({}))
    throw new Error(body.message || res.statusText || `HTTP ${res.status}`)
  }
  if (res.status === 204) return undefined as T
  return res.json()
}

export async function identity<T>(path: string, init: RequestInit = {}): Promise<T> {
  const res = await fetch(`${IDENTITY_BASE}${path}`, {
    ...init,
    headers: {
      'Content-Type': 'application/json',
      ...authHeader(),
      ...(init.headers || {}),
    },
  })
  if (!res.ok) {
    const body = await res.json().catch(() => ({}))
    throw new Error(body.message || body.detail || res.statusText || `HTTP ${res.status}`)
  }
  return res.json()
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
  const res = await fetch(`${IDENTITY_BASE}/connect/token`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
    body,
  })
  const data = await res.json()
  if (!res.ok) {
    throw new Error(data.error_description || data.error || 'Login failed')
  }
  localStorage.setItem('access_token', data.access_token)
  if (data.refresh_token) localStorage.setItem('refresh_token', data.refresh_token)
  return data
}

export function logout() {
  localStorage.removeItem('access_token')
  localStorage.removeItem('refresh_token')
}
