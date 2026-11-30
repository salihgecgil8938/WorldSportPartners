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
  <div class="auth-scene">
    <img class="scene-media" src="/images/partners-arrival.jpg" alt="" width="1600" height="900" />
    <div class="scene-veil" aria-hidden="true" />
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
      <p v-if="error" class="wsp-err">{{ error }}</p>
      <p v-if="message" class="wsp-ok">{{ message }}</p>
      <button class="wsp-btn" type="submit" :disabled="loading">{{ t('auth.registerCta') }}</button>
    </form>
  </div>
</template>

<style scoped>
.auth-scene {
  position: relative;
  min-height: calc(100vh - 72px);
  display: grid;
  place-items: center;
  padding: 2rem 1.25rem;
  overflow: hidden;
  isolation: isolate;
}
.scene-media {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
  object-fit: cover;
  object-position: center 35%;
  z-index: 0;
}
.scene-veil {
  position: absolute;
  inset: 0;
  z-index: 1;
  background:
    linear-gradient(145deg, rgba(247,251,250,.9) 0%, rgba(238,245,244,.74) 48%, rgba(247,251,250,.58) 100%);
}
.auth-card {
  position: relative;
  z-index: 2;
  width: min(440px, 100%);
  margin: 0;
}
.eyebrow {
  margin: 0 0 .4rem;
  color: var(--wsp-accent-strong);
  font-weight: 600;
  letter-spacing: .06em;
  text-transform: uppercase;
  font-size: .75rem;
}
h1 { margin: 0; font-size: 1.85rem; }
</style>
