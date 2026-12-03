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
  <div class="wsp-panel auth-card wsp-stack">
    <h1>{{ t('auth.confirmTitle') }}</h1>
    <p v-if="message" class="wsp-ok">{{ message }}</p>
    <p v-if="error" class="wsp-err">{{ error }}</p>
    <router-link class="wsp-btn" to="/login">{{ t('nav.login') }}</router-link>
  </div>
</template>

<style scoped>
.auth-card { max-width: 440px; margin: 1rem auto; }
h1 { margin: 0; font-size: 1.6rem; }
</style>
