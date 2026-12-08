import { getApiBase, getIdentityBase } from '../config'

function authHeader(): HeadersInit {
  const token = localStorage.getItem('access_token')
  return token ? { Authorization: `Bearer ${token}` } : {}
}

function backendDownMessage(kind: 'api' | 'identity') {
  return kind === 'identity'
    ? 'Cannot reach the identity server. For local: start Identity (:5200). For publish: set identityBase / VITE_IDENTITY_BASE to your hosted API gateway.'
    : 'Cannot reach the API. For local: start API (:5100). For publish: set apiBase / VITE_API_BASE to your hosted API gateway.'
}

async function parseJsonOrThrow(res: Response, kind: 'api' | 'identity') {
  const text = await res.text()
  if (!text) {
    if (!res.ok) throw new Error(backendDownMessage(kind))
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

export async function api<T>(path: string, init: RequestInit = {}): Promise<T> {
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
  if (!res.ok) {
    const body = await parseJsonOrThrow(res, 'api').catch(() => ({}))
    throw new Error((body as any)?.message || res.statusText || `HTTP ${res.status}`)
  }
  if (res.status === 204) return undefined as T
  return (await parseJsonOrThrow(res, 'api')) as T
}

export async function identity<T>(path: string, init: RequestInit = {}): Promise<T> {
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
  if (!res.ok) {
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
  return data
}

export function logout() {
  localStorage.removeItem('access_token')
  localStorage.removeItem('refresh_token')
}
