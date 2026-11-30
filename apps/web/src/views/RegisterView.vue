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
  <form class="card" @submit.prevent="submit">
    <h1>{{ t('auth.registerTitle') }}</h1>
    <label>{{ t('auth.email') }}<input v-model="email" type="email" required /></label>
    <label>{{ t('auth.password') }}<input v-model="password" type="password" required minlength="8" /></label>
    <div v-if="siteKey" class="cf-turnstile" :data-sitekey="siteKey" data-callback="onTurnstileSuccess" />
    <p v-else class="hint">{{ t('auth.devCaptchaHint') }}</p>
    <p v-if="error" class="err">{{ error }}</p>
    <p v-if="message" class="ok">{{ message }}</p>
    <button type="submit" :disabled="loading">{{ t('auth.registerTitle') }}</button>
  </form>
</template>

<style scoped>
.card { background: rgba(255,255,255,.04); border: 1px solid rgba(255,255,255,.08); border-radius: 12px; padding: 1.5rem; display: grid; gap: .85rem; max-width: 420px; }
label { display: grid; gap: .35rem; font-size: .9rem; }
input { padding: .55rem .7rem; border-radius: 8px; border: 1px solid rgba(255,255,255,.15); background: #0b1f1d; color: #fff; }
button { background: #14b8a6; color: #042f2e; border: 0; border-radius: 8px; padding: .65rem; font-weight: 700; cursor: pointer; }
.err { color: #fca5a5; margin: 0; }
.ok { color: #6ee7b7; margin: 0; }
.hint { color: #94a3b8; font-size: .85rem; margin: 0; }
</style>
