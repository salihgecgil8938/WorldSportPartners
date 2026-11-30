<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { identity } from '../api/client'

const { t } = useI18n()
const email = ref('')
const password = ref('')
const captchaToken = ref('')
const siteKey = ref('')
const message = ref('')
const error = ref('')
const loading = ref(false)

onMounted(async () => {
  try {
    const data = await identity<{ siteKey: string }>('/account/captcha-sitekey')
    siteKey.value = data.siteKey || ''
    if (!siteKey.value) captchaToken.value = 'dev-bypass'
    else {
      const s = document.createElement('script')
      s.src = 'https://challenges.cloudflare.com/turnstile/v0/api.js'
      s.async = true
      document.head.appendChild(s)
      ;(window as any).onTurnstileSuccess = (token: string) => { captchaToken.value = token }
    }
  } catch {
    captchaToken.value = 'dev-bypass'
  }
})

async function submit() {
  error.value = ''
  message.value = ''
  if (!captchaToken.value) {
    error.value = t('auth.captchaRequired')
    return
  }
  loading.value = true
  try {
    await identity('/account/register', {
      method: 'POST',
      body: JSON.stringify({ email: email.value, password: password.value, captchaToken: captchaToken.value }),
    })
    message.value = t('auth.registerSuccess')
  } catch (e: any) {
    error.value = e.message || 'Error'
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <form class="wsp-panel auth-card wsp-stack" @submit.prevent="submit">
    <div>
      <p class="eyebrow">{{ t('brand') }}</p>
      <h1>{{ t('auth.registerTitle') }}</h1>
    </div>
    <label class="wsp-label">{{ t('auth.email') }}
      <input v-model="email" class="wsp-input" type="email" required />
    </label>
    <label class="wsp-label">{{ t('auth.password') }}
      <input v-model="password" class="wsp-input" type="password" required minlength="8" />
    </label>
    <div v-if="siteKey" class="cf-turnstile" :data-sitekey="siteKey" data-callback="onTurnstileSuccess" />
    <p v-else class="wsp-muted">{{ t('auth.devCaptchaHint') }}</p>
    <p v-if="error" class="wsp-err">{{ error }}</p>
    <p v-if="message" class="wsp-ok">{{ message }}</p>
    <button class="wsp-btn" type="submit" :disabled="loading">{{ t('auth.registerTitle') }}</button>
  </form>
</template>

<style scoped>
.auth-card { max-width: 440px; margin: 1rem auto; }
.eyebrow { margin: 0 0 .35rem; color: #5eead4; font-weight: 600; letter-spacing: .04em; text-transform: uppercase; font-size: .75rem; }
h1 { margin: 0; font-size: 1.8rem; }
</style>
