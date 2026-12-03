<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { identity } from '../api/client'

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const password = ref('')
const confirm = ref('')
const error = ref('')
const message = ref('')
const loading = ref(false)

const userId = computed(() => String(route.query.userId || ''))
const token = computed(() => String(route.query.token || ''))
const linkReady = computed(() => !!userId.value && !!token.value)

onMounted(() => {
  if (!linkReady.value) error.value = t('auth.resetInvalid')
})

async function submit() {
  error.value = ''
  message.value = ''
  if (!linkReady.value) {
    error.value = t('auth.resetInvalid')
    return
  }
  if (password.value.length < 8) {
    error.value = t('auth.resetTooShort')
    return
  }
  if (password.value !== confirm.value) {
    error.value = t('auth.resetMismatch')
    return
  }
  loading.value = true
  try {
    await identity('/account/reset-password', {
      method: 'POST',
      body: JSON.stringify({
        userId: userId.value,
        token: token.value,
        newPassword: password.value,
      }),
    })
    message.value = t('auth.resetSuccess')
    window.setTimeout(() => router.push({ name: 'login' }), 1800)
  } catch (e: any) {
    error.value = e.message || t('auth.resetInvalid')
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
      <p class="visual-caption">{{ t('brand') }}</p>
    </aside>
    <section class="form-side">
      <form class="wsp-panel auth-card wsp-stack wsp-rise" @submit.prevent="submit">
        <div class="intro">
          <p class="eyebrow">{{ t('brand') }}</p>
          <h1>{{ t('auth.resetTitle') }}</h1>
          <p class="wsp-muted sub">{{ t('auth.resetLead') }}</p>
        </div>
        <label class="wsp-label">{{ t('auth.newPassword') }}
          <input v-model="password" class="wsp-input" type="password" required minlength="8" autocomplete="new-password" />
        </label>
        <label class="wsp-label">{{ t('auth.confirmPassword') }}
          <input v-model="confirm" class="wsp-input" type="password" required minlength="8" autocomplete="new-password" />
        </label>
        <p v-if="error" class="wsp-err">{{ error }}</p>
        <p v-if="message" class="wsp-ok">{{ message }}</p>
        <button class="wsp-btn wide" type="submit" :disabled="loading || !!message || !linkReady">
          {{ t('auth.resetCta') }}
        </button>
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
  position: absolute; z-index: 2; left: 1.6rem; bottom: 1.6rem; margin: 0;
  font-family: var(--font-display); font-size: clamp(1.5rem, 2.5vw, 2.1rem); color: #f7fbfa;
  text-shadow: 0 10px 28px rgba(0,0,0,.28);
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
h1 { margin: 0; font-size: clamp(1.55rem, 3vw, 1.9rem); }
.sub { margin: 0; font-size: .95rem; line-height: 1.5; }
.wide { width: 100%; }
.switch { margin: 0; text-align: center; }
@media (max-width: 860px) {
  .auth-layout {
    grid-template-columns: 1fr;
    grid-template-rows: minmax(190px, 30vh) 1fr;
  }
  .visual { min-height: 190px; }
  .form-side { align-content: start; padding-top: 1.35rem; }
}
</style>
