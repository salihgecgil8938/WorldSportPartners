import { onBeforeUnmount, onMounted, ref } from 'vue'
import { identity } from '../api/client'

declare global {
  interface Window {
    [key: string]: unknown
    turnstile?: {
      render: (
        el: HTMLElement,
        options: Record<string, unknown>,
      ) => string
      reset: (widgetId?: string) => void
      remove: (widgetId: string) => void
    }
  }
}

async function loadTurnstileScript() {
  if (window.turnstile) return
  const existing = document.querySelector<HTMLScriptElement>('script[data-ttc-turnstile]')
  if (existing) {
    await new Promise<void>((resolve, reject) => {
      if (window.turnstile) {
        resolve()
        return
      }
      existing.addEventListener('load', () => resolve(), { once: true })
      existing.addEventListener('error', () => reject(new Error('Turnstile script failed')), { once: true })
    })
    return
  }

  await new Promise<void>((resolve, reject) => {
    const s = document.createElement('script')
    // Implicit mode keeps login/register data-attribute widgets working;
    // Contact modal still uses turnstile.render() for dynamic mounts.
    s.src = 'https://challenges.cloudflare.com/turnstile/v0/api.js'
    s.async = true
    s.defer = true
    s.dataset.ttcTurnstile = '1'
    s.onload = () => resolve()
    s.onerror = () => reject(new Error('Turnstile script failed'))
    document.head.appendChild(s)
  })
}

export function useTurnstile(callbackNamePrefix = 'onTurnstile') {
  const siteKey = ref('')
  const captchaToken = ref('')
  const callbackName = `${callbackNamePrefix}_${Math.random().toString(36).slice(2, 9)}`
  let widgetId: string | null = null

  onMounted(async () => {
    ;(window as any)[callbackName] = (token: string) => {
      captchaToken.value = token
    }
    try {
      const data = await identity<{ siteKey: string }>('/account/captcha-sitekey')
      siteKey.value = data.siteKey || ''
      if (!siteKey.value) {
        captchaToken.value = 'dev-bypass'
        return
      }
      await loadTurnstileScript().catch(() => {
        /* Login/register implicit widgets may still work if script loads later */
      })
    } catch {
      captchaToken.value = 'dev-bypass'
    }
  })

  onBeforeUnmount(() => {
    delete (window as any)[callbackName]
    if (widgetId && window.turnstile) {
      try {
        window.turnstile.remove(widgetId)
      } catch {
        /* ignore */
      }
      widgetId = null
    }
  })

  async function renderInto(el: HTMLElement | null) {
    if (!el) return
    if (!siteKey.value) return
    captchaToken.value = ''
    await loadTurnstileScript()
    if (!window.turnstile) return

    if (widgetId) {
      try {
        window.turnstile.remove(widgetId)
      } catch {
        /* ignore */
      }
      widgetId = null
    }
    el.innerHTML = ''
    widgetId = window.turnstile.render(el, {
      sitekey: siteKey.value,
      callback: (token: string) => {
        captchaToken.value = token
      },
      'expired-callback': () => {
        captchaToken.value = ''
      },
      'error-callback': () => {
        captchaToken.value = ''
      },
    })
  }

  function resetWidget() {
    captchaToken.value = ''
    if (widgetId && window.turnstile) {
      try {
        window.turnstile.reset(widgetId)
      } catch {
        /* ignore */
      }
    }
  }

  return { siteKey, captchaToken, callbackName, renderInto, resetWidget }
}
