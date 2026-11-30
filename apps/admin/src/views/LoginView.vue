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
  <form class="adm-panel card" @submit.prevent="submit">
    <p class="eyebrow">WorldSportPartners</p>
    <h1>{{ t('auth.login') }}</h1>
    <label>{{ t('auth.email') }}<input v-model="email" class="adm-input" type="email" required /></label>
    <label>{{ t('auth.password') }}<input v-model="password" class="adm-input" type="password" required /></label>
    <p v-if="error" class="err">{{ error }}</p>
    <button class="adm-btn" type="submit">{{ t('auth.login') }}</button>
  </form>
</template>

<style scoped>
.card { max-width: 420px; margin: 4rem auto; display: grid; gap: .85rem; }
.eyebrow {
  margin: 0;
  color: #5f8fa8;
  text-transform: uppercase;
  letter-spacing: .06em;
  font-size: .75rem;
  font-weight: 700;
}
h1 { margin: 0; }
label { display: grid; gap: .35rem; color: var(--adm-muted); font-size: .92rem; font-weight: 500; }
.err { color: #c45c6a; margin: 0; }
</style>
