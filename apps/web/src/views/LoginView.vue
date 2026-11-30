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
  <div class="auth-scene">
    <img class="scene-media" src="/images/atmosphere-paddle.jpg" alt="" width="1200" height="900" />
    <div class="scene-veil" aria-hidden="true" />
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
  object-position: center;
  z-index: 0;
}
.scene-veil {
  position: absolute;
  inset: 0;
  z-index: 1;
  background:
    linear-gradient(135deg, rgba(247,251,250,.88) 0%, rgba(238,245,244,.72) 45%, rgba(247,251,250,.55) 100%);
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
