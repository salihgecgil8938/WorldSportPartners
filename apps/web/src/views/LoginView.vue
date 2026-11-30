<script setup lang="ts">
import { ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'

const { t } = useI18n()
const auth = useAuthStore()
const router = useRouter()
const route = useRoute()
const email = ref('')
const password = ref('')
const error = ref('')
const loading = ref(false)

async function submit() {
  error.value = ''
  loading.value = true
  try {
    await auth.login(email.value, password.value)
    router.push((route.query.redirect as string) || '/')
  } catch (e: any) {
    const raw = (e.message || '').toLowerCase()
    if (raw.includes('email not confirmed')) error.value = t('auth.emailNotConfirmed')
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
      <img
        src="/images/atmosphere-paddle.jpg"
        alt=""
        width="1200"
        height="900"
        decoding="async"
      />
      <div class="visual-veil" />
      <p class="visual-caption">{{ t('brand') }}</p>
    </aside>
    <section class="form-side">
      <form class="wsp-panel auth-card wsp-stack" @submit.prevent="submit">
        <div>
          <p class="eyebrow">{{ t('brand') }}</p>
          <h1>{{ t('auth.loginTitle') }}</h1>
        </div>
        <label class="wsp-label">{{ t('auth.email') }}
          <input v-model="email" class="wsp-input" type="email" required autocomplete="username" />
        </label>
        <label class="wsp-label">{{ t('auth.password') }}
          <input v-model="password" class="wsp-input" type="password" required minlength="8" autocomplete="current-password" />
        </label>
        <p v-if="error" class="wsp-err">{{ error }}</p>
        <button class="wsp-btn" type="submit" :disabled="loading">{{ t('auth.loginCta') }}</button>
        <p class="wsp-muted">
          <router-link to="/register">{{ t('nav.register') }}</router-link>
        </p>
      </form>
    </section>
  </div>
</template>

<style scoped>
.auth-layout {
  min-height: calc(100vh - 72px);
  display: grid;
  grid-template-columns: minmax(0, 1.05fr) minmax(320px, 0.95fr);
}
.visual {
  position: relative;
  overflow: hidden;
  isolation: isolate;
  min-height: 100%;
}
.visual img {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
  object-fit: cover;
  object-position: 55% 45%;
}
.visual-veil {
  position: absolute;
  inset: 0;
  z-index: 1;
  background: linear-gradient(180deg, rgba(247,251,250,.18) 0%, rgba(42,51,64,.35) 100%);
}
.visual-caption {
  position: absolute;
  z-index: 2;
  left: 1.5rem;
  bottom: 1.5rem;
  margin: 0;
  font-family: var(--font-display);
  font-size: clamp(1.4rem, 2.4vw, 2rem);
  color: #f7fbfa;
  text-shadow: 0 8px 24px rgba(0,0,0,.25);
}
.form-side {
  display: grid;
  place-items: center;
  padding: clamp(1.25rem, 4vw, 2.5rem);
  background:
    radial-gradient(ellipse at 80% 0%, rgba(168,216,208,.28), transparent 45%),
    linear-gradient(180deg, #f7fbfa, #eef5f4);
}
.auth-card {
  width: min(420px, 100%);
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
h1 { margin: 0; font-size: clamp(1.55rem, 3vw, 1.85rem); }

@media (max-width: 860px) {
  .auth-layout {
    grid-template-columns: 1fr;
    grid-template-rows: minmax(180px, 28vh) 1fr;
  }
  .visual { min-height: 180px; }
  .visual img { object-position: center 40%; }
  .visual-caption { left: 1.1rem; bottom: 1rem; font-size: 1.35rem; }
  .form-side { align-content: start; padding-top: 1.25rem; }
}
</style>
