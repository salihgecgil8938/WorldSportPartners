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
    router.push((route.query.redirect as string) || '/profile')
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
  <form class="card" @submit.prevent="submit">
    <h1>{{ t('auth.loginTitle') }}</h1>
    <label>{{ t('auth.email') }}<input v-model="email" type="email" required /></label>
    <label>{{ t('auth.password') }}<input v-model="password" type="password" required minlength="8" /></label>
    <p v-if="error" class="err">{{ error }}</p>
    <button type="submit" :disabled="loading">{{ t('auth.loginTitle') }}</button>
  </form>
</template>

<style scoped>
.card { background: rgba(255,255,255,.04); border: 1px solid rgba(255,255,255,.08); border-radius: 12px; padding: 1.5rem; display: grid; gap: .85rem; max-width: 420px; }
label { display: grid; gap: .35rem; font-size: .9rem; }
input { padding: .55rem .7rem; border-radius: 8px; border: 1px solid rgba(255,255,255,.15); background: #0b1f1d; color: #fff; }
button { background: #14b8a6; color: #042f2e; border: 0; border-radius: 8px; padding: .65rem; font-weight: 700; cursor: pointer; }
.err { color: #fca5a5; margin: 0; }
</style>
