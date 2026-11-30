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
</template>

<style scoped>
.auth-card { max-width: 440px; margin: 1.5rem auto; }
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
