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
  <div class="auth-layout">
    <aside class="visual" aria-hidden="true">
      <img src="/images/partners-arrival.jpg" alt="" width="1600" height="900" decoding="async" />
      <div class="visual-veil" />
      <p class="visual-caption">{{ t('home.momentTitle') }}</p>
    </aside>
    <section class="form-side">
      <form class="wsp-panel auth-card wsp-stack wsp-rise" @submit.prevent="submit">
        <div class="intro">
          <p class="eyebrow">{{ t('brand') }}</p>
          <h1>{{ t('auth.registerTitle') }}</h1>
          <p class="wsp-muted sub">{{ t('home.lead') }}</p>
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
        <button class="wsp-btn wide" type="submit" :disabled="loading">{{ t('auth.registerCta') }}</button>
        <p class="switch wsp-muted">
          <router-link to="/login">{{ t('nav.login') }}</router-link>
        </p>
      </form>
    </section>
  </div>
</template>

<style scoped>
.auth-layout {
  min-height: calc(100vh - 68px);
  display: grid;
  grid-template-columns: minmax(0, 1.08fr) minmax(340px, 0.92fr);
}
.visual { position: relative; overflow: hidden; isolation: isolate; min-height: 100%; }
.visual img {
  position: absolute; inset: 0; width: 100%; height: 100%;
  object-fit: cover; object-position: center 35%;
}
.visual-veil {
  position: absolute; inset: 0; z-index: 1;
  background: linear-gradient(180deg, rgba(247,251,250,.1) 0%, rgba(36,48,60,.48) 100%);
}
.visual-caption {
  position: absolute; z-index: 2; left: 1.6rem; right: 1.6rem; bottom: 1.6rem; margin: 0;
  font-family: var(--font-display); font-size: clamp(1.4rem, 2.4vw, 2rem); color: #f7fbfa;
  text-shadow: 0 10px 28px rgba(0,0,0,.28); max-width: 16ch;
}
.form-side {
  display: grid; place-items: center;
  padding: clamp(1.35rem, 4vw, 2.6rem);
  background:
    radial-gradient(ellipse at 85% 0%, rgba(186,210,230,.34), transparent 48%),
    linear-gradient(185deg, #f8fbfa, #eaf3f1);
}
.auth-card { width: min(440px, 100%); margin: 0; gap: 1.05rem; }
.intro { display: grid; gap: .35rem; }
.eyebrow {
  margin: 0; color: var(--wsp-accent-strong); font-weight: 650;
  letter-spacing: .08em; text-transform: uppercase; font-size: .72rem;
}
h1 { margin: 0; font-size: clamp(1.65rem, 3vw, 2rem); }
.sub { margin: 0; font-size: .95rem; line-height: 1.5; }
.wide { width: 100%; }
.switch { margin: 0; text-align: center; }
@media (max-width: 860px) {
  .auth-layout {
    grid-template-columns: 1fr;
    grid-template-rows: minmax(190px, 30vh) 1fr;
  }
  .visual { min-height: 190px; }
  .visual img { object-position: 60% 30%; }
  .visual-caption { left: 1.15rem; bottom: 1.05rem; font-size: 1.35rem; }
  .form-side { align-content: start; padding-top: 1.35rem; }
}
</style>
