type RuntimeConfig = {
  apiBase: string
  identityBase: string
}

declare global {
  interface Window {
    __TTC_CONFIG__?: Partial<RuntimeConfig>
  }
}

const fromEnv: RuntimeConfig = {
  apiBase: (import.meta.env.VITE_API_BASE as string | undefined) || '',
  identityBase: (import.meta.env.VITE_IDENTITY_BASE as string | undefined) || '',
}

let runtime: RuntimeConfig = { ...fromEnv }

/** Load optional /runtime-config.json (publish-time override). Never throws. */
export async function loadRuntimeConfig(): Promise<void> {
  try {
    const res = await fetch('/runtime-config.json', { cache: 'no-store' })
    if (!res.ok) return
    const data = (await res.json()) as Partial<RuntimeConfig>
    runtime = {
      apiBase: (data.apiBase ?? window.__TTC_CONFIG__?.apiBase ?? fromEnv.apiBase) || '',
      identityBase:
        (data.identityBase ?? window.__TTC_CONFIG__?.identityBase ?? fromEnv.identityBase) || '',
    }
  } catch {
    /* keep env defaults */
  }
}

export function getApiBase(): string {
  return runtime.apiBase || window.__TTC_CONFIG__?.apiBase || fromEnv.apiBase || ''
}

export function getIdentityBase(): string {
  return runtime.identityBase || window.__TTC_CONFIG__?.identityBase || fromEnv.identityBase || ''
}
