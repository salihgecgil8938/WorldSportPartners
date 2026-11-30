<script setup lang="ts">
import { ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { login } from '../api/client'

const { t } = useI18n()
const router = useRouter()
const email = ref('admin@worldsportpartners.local')
const password = ref('ChangeMe_Admin1!')
const error = ref('')

async function submit() {
  error.value = ''
  try {
    await login(email.value, password.value)
    router.push('/sports')
  } catch (e: any) {
    error.value = e.message
  }
}
</script>

<template>
  <form class="card" @submit.prevent="submit">
    <h1>{{ t('auth.login') }}</h1>
    <label>{{ t('auth.email') }}<input v-model="email" type="email" required /></label>
    <label>{{ t('auth.password') }}<input v-model="password" type="password" required /></label>
    <p v-if="error" class="err">{{ error }}</p>
    <button type="submit">{{ t('auth.login') }}</button>
  </form>
</template>

<style scoped>
.card { max-width: 400px; margin: 4rem auto; display: grid; gap: .75rem; background: rgba(255,255,255,.04); padding: 1.5rem; border-radius: 12px; }
input { padding: .5rem; border-radius: 8px; border: 1px solid #334155; background: #0f172a; color: #fff; width: 100%; }
button { background: #38bdf8; border: 0; padding: .6rem; border-radius: 8px; font-weight: 700; cursor: pointer; }
.err { color: #fca5a5; }
</style>
