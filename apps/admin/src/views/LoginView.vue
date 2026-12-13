<script setup lang="ts">
import { ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { login } from '../api/client'

const { t } = useI18n()
const router = useRouter()
const email = ref('')
const password = ref('')
const error = ref('')
const loading = ref(false)

async function submit() {
  error.value = ''
  loading.value = true
  try {
    await login(email.value, password.value)
    router.push('/sports')
  } catch (e: any) {
    const raw = (e.message || '').toLowerCase()
    if (raw.includes('cannot reach') || raw.includes('non-json') || raw.includes('identity server'))
      error.value = t('auth.backendUnavailable')
    else if (raw.includes('admin role required')) error.value = t('auth.adminRequired')
    else error.value = e.message
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <div class="auth">
    <div class="panel adm-panel">
      <p class="eyebrow">Table Tennis Community</p>
      <h1>{{ t('brand') }}</h1>
      <p class="adm-muted lead">{{ t('auth.login') }}</p>
      <form class="form" @submit.prevent="submit">
        <label>{{ t('auth.email') }}
          <input v-model="email" class="adm-input" type="email" autocomplete="username" required />
        </label>
        <label>{{ t('auth.password') }}
          <input v-model="password" class="adm-input" type="password" autocomplete="current-password" required />
        </label>
        <p v-if="error" class="err">{{ error }}</p>
        <button class="adm-btn wide" type="submit" :disabled="loading">{{ t('auth.login') }}</button>
      </form>
    </div>
  </div>
</template>

<style scoped>
.auth {
  min-height: 100vh;
  display: grid;
  place-items: center;
  padding: 1.5rem;
  background:
    radial-gradient(ellipse at 20% 0%, rgba(186,210,230,.55), transparent 45%),
    radial-gradient(ellipse at 90% 100%, rgba(168,216,208,.35), transparent 40%);
}
.panel {
  width: min(440px, 100%);
  display: grid;
  gap: .85rem;
}
.eyebrow {
  margin: 0;
  color: var(--adm-accent-strong);
  text-transform: uppercase;
  letter-spacing: .08em;
  font-size: .72rem;
  font-weight: 700;
}
h1 { margin: 0; font-size: 1.85rem; }
.lead { margin: 0; }
.form { display: grid; gap: .85rem; }
label { display: grid; gap: .35rem; color: var(--adm-muted); font-size: .9rem; font-weight: 500; }
.err { color: #b84d5c; margin: 0; }
.wide { width: 100%; }
</style>
