const API_BASE = import.meta.env.VITE_API_BASE || ''
const IDENTITY_BASE = import.meta.env.VITE_IDENTITY_BASE || ''

function authHeader(): HeadersInit {
  const token = localStorage.getItem('admin_access_token')
  return token ? { Authorization: `Bearer ${token}` } : {}
}

export async function api<T>(path: string, init: RequestInit = {}): Promise<T> {
  const res = await fetch(`${API_BASE}${path}`, {
    ...init,
    headers: { 'Content-Type': 'application/json', ...authHeader(), ...(init.headers || {}) },
  })
  if (!res.ok) {
    const body = await res.json().catch(() => ({}))
    throw new Error(body.message || res.statusText)
  }
  if (res.status === 204) return undefined as T
  return res.json()
}

export async function identity<T>(path: string, init: RequestInit = {}): Promise<T> {
  const res = await fetch(`${IDENTITY_BASE}${path}`, {
    ...init,
    headers: { 'Content-Type': 'application/json', ...(init.headers || {}) },
  })
  if (!res.ok) {
    const body = await res.json().catch(() => ({}))
    throw new Error(body.message || body.detail || res.statusText)
  }
  return res.json()
}

export async function login(email: string, password: string, captchaToken: string) {
  if (!captchaToken) throw new Error('Captcha token required')
  const body = new URLSearchParams({
    grant_type: 'password',
    username: email,
    password,
    client_id: 'admin-spa',
    scope: 'openid email profile roles api offline_access',
    captcha_token: captchaToken,
  })
  const res = await fetch(`${IDENTITY_BASE}/connect/token`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
    body,
  })
  const data = await res.json()
  if (!res.ok) throw new Error(data.error_description || data.error || 'Login failed')
  localStorage.setItem('admin_access_token', data.access_token)
  return data
}

export function logout() {
  localStorage.removeItem('admin_access_token')
}
