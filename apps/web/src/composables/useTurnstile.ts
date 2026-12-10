import { onBeforeUnmount, onMounted, ref } from 'vue'
import { identity } from '../api/client'

declare global {
  interface Window {
    [key: string]: unknown
  }
}

export function useTurnstile(callbackNamePrefix = 'onTurnstile') {
  const siteKey = ref('')
  const captchaToken = ref('')
  const callbackName = `${callbackNamePrefix}_${Math.random().toString(36).slice(2, 9)}`

  onMounted(async () => {
    ;(window as any)[callbackName] = (token: string) => {
      captchaToken.value = token
    }
    try {
      // Prefer Identity site key (shared Cloudflare widget); fall back gracefully.
      const data = await identity<{ siteKey: string }>('/account/captcha-sitekey')
      siteKey.value = data.siteKey || ''
      if (!siteKey.value) {
        captchaToken.value = 'dev-bypass'
        return
      }
      if (!(window as any).turnstile) {
        await new Promise<void>((resolve, reject) => {
          const s = document.createElement('script')
          s.src = 'https://challenges.cloudflare.com/turnstile/v0/api.js'
          s.async = true
          s.onload = () => resolve()
          s.onerror = () => reject(new Error('Turnstile script failed'))
          document.head.appendChild(s)
        }).catch(() => {
          /* widget may still render via data attributes after delayed load */
        })
      }
    } catch {
      captchaToken.value = 'dev-bypass'
    }
  })

  onBeforeUnmount(() => {
    delete (window as any)[callbackName]
  })

  return { siteKey, captchaToken, callbackName }
}
