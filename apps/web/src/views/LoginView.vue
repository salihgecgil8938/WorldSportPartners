<script setup lang="ts">
import { ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { useTurnstile } from '../composables/useTurnstile'
import { useAuthStore } from '../stores/auth'

const { t } = useI18n()
const auth = useAuthStore()
const router = useRouter()
const route = useRoute()
const { siteKey, captchaToken, callbackName } = useTurnstile('onLoginCaptcha')
const email = ref('')
const password = ref('')
const error = ref('')
const loading = ref(false)

async function submit() {
  error.value = ''
  if (!captchaToken.value) {
    error.value = t('auth.captchaRequired')
    return
  }
  loading.value = true
  try {
    await auth.login(email.value, password.value, captchaToken.value)
    const raw = typeof route.query.redirect === 'string' ? route.query.redirect : ''
    const safe = raw.startsWith('/') && !raw.startsWith('//') ? raw : '/'
    router.push(safe)
  } catch (e: any) {
    const raw = (e.message || '').toLowerCase()
    if (raw.includes('cannot reach') || raw.includes('non-json') || raw.includes('identity server') || raw.includes('vite_identity'))
      error.value = t('auth.backendUnavailable')
    else if (raw.includes('email not confirmed')) error.value = t('auth.emailNotConfirmed')
    else if (raw.includes('admin accounts must use') || raw.includes('admin panel')) error.value = t('auth.adminUsePanel')
    else if (raw.includes('captcha')) error.value = t('auth.captchaRequired')
    else if (raw.includes('invalid credentials') || raw.includes('invalid_grant')) error.value = t('auth.invalidCredentials')
    else error.value = e.message || 'Error'
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <div class="auth-layout">
    <aside class="visual" aria-hidden="true">
      <img src="/images/atmosphere-paddle.jpg" alt="" width="1200" height="900" decoding="async" />
      <div class="visual-veil" />
      <p class="visual-caption">{{ t('brand') }}</p>
    </aside>
    <section class="form-side">
      <form class="wsp-panel auth-card wsp-stack wsp-rise" @submit.prevent="submit">
        <div class="intro">
          <p class="eyebrow">{{ t('brand') }}</p>
          <h1>{{ t('auth.loginTitle') }}</h1>
          <p class="wsp-muted sub">{{ t('home.loggedLead') }}</p>
        </div>
        <label class="wsp-label">{{ t('auth.email') }}
          <input v-model="email" class="wsp-input" type="email" required autocomplete="username" />
        </label>
        <label class="wsp-label">{{ t('auth.password') }}
          <input v-model="password" class="wsp-input" type="password" required minlength="8" autocomplete="current-password" />
        </label>
        <p class="forgot">
          <router-link to="/forgot-password">{{ t('auth.forgotLink') }}</router-link>
        </p>
        <div v-if="siteKey" class="cf-turnstile" :data-sitekey="siteKey" :data-callback="callbackName" />
        <p v-if="error" class="wsp-err">{{ error }}</p>
        <p v-if="error === t('auth.emailNotConfirmed')" class="forgot">
          <router-link to="/confirm-email?status=fail">{{ t('auth.resendConfirm') }}</router-link>
        </p>
        <button class="wsp-btn wide" type="submit" :disabled="loading">{{ t('auth.loginCta') }}</button>
        <p class="switch wsp-muted">
          <router-link to="/register">{{ t('nav.register') }}</router-link>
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
  object-fit: cover; object-position: 55% 45%;
  transform: scale(1.03);
}
.visual-veil {
  position: absolute; inset: 0; z-index: 1;
  background:
    linear-gradient(180deg, rgba(247,251,250,.14) 0%, rgba(36,48,60,.45) 100%),
    linear-gradient(90deg, transparent 40%, rgba(36,48,60,.12) 100%);
}
.visual-caption {
  position: absolute; z-index: 2; left: 1.6rem; bottom: 1.6rem; margin: 0;
  font-family: var(--font-display); font-size: clamp(1.5rem, 2.5vw, 2.1rem); color: #f7fbfa;
  text-shadow: 0 10px 28px rgba(0,0,0,.28);
}
.form-side {
  display: grid; place-items: center;
  padding: clamp(1.35rem, 4vw, 2.6rem);
  background:
    radial-gradient(ellipse at 85% 0%, rgba(168,216,208,.32), transparent 48%),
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
.forgot { margin: -.25rem 0 0; text-align: right; font-size: .9rem; }
.forgot a { color: var(--wsp-accent-strong); text-decoration: none; font-weight: 500; }
.forgot a:hover { text-decoration: underline; }
.switch { margin: 0; text-align: center; }
@media (max-width: 860px) {
  .auth-layout {
    grid-template-columns: 1fr;
    grid-template-rows: minmax(190px, 30vh) 1fr;
  }
  .visual { min-height: 190px; }
  .visual img { object-position: center 40%; }
  .visual-caption { left: 1.15rem; bottom: 1.05rem; font-size: 1.4rem; }
  .form-side { align-content: start; padding-top: 1.35rem; }
}
</style>
