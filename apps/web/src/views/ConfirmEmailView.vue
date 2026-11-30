<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'
import { identity } from '../api/client'

const { t } = useI18n()
const route = useRoute()
const message = ref('')
const error = ref('')

onMounted(async () => {
  try {
    await identity('/account/confirm-email', {
      method: 'POST',
      body: JSON.stringify({ userId: route.query.userId, token: route.query.token }),
    })
    message.value = t('auth.confirmSuccess')
  } catch (e: any) {
    error.value = e.message || 'Error'
  }
})
</script>

<template>
  <div class="card">
    <h1>{{ t('auth.confirmTitle') }}</h1>
    <p v-if="message" class="ok">{{ message }}</p>
    <p v-if="error" class="err">{{ error }}</p>
    <router-link to="/login">{{ t('nav.login') }}</router-link>
  </div>
</template>

<style scoped>
.card { background: rgba(255,255,255,.04); border: 1px solid rgba(255,255,255,.08); border-radius: 12px; padding: 1.5rem; max-width: 420px; }
.ok { color: #6ee7b7; } .err { color: #fca5a5; }
a { color: #5eead4; }
</style>
