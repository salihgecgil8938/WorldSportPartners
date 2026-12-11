<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'
import { identity } from '../api/client'
import { useTurnstile } from '../composables/useTurnstile'

const { t } = useI18n()
const route = useRoute()
const message = ref('')
const error = ref('')
const busy = ref(false)
const showResend = ref(false)
const resendNote = ref('')
const { siteKey, captchaToken, callbackName } = useTurnstile('onConfirmResendCaptcha')

const form = reactive({ email: '' })

function q(name: string) {
  const v = route.query[name]
  return Array.isArray(v) ? String(v[0] ?? '') : String(v ?? '')
}

function normalizeToken(raw: string) {
  return raw.replace(/\s+/g, '')
}

onMounted(async () => {
  const status = q('status')
  const statusMessage = q('message')
  if (status === 'ok') {
    message.value = statusMessage || t('auth.confirmSuccess')
    return
  }
  if (status === 'fail') {
    error.value = statusMessage || t('auth.confirmFailed')
    showResend.value = true
    return
  }

  const userId = q('userId')
  const token = normalizeToken(q('token'))
  if (!userId || !token) {
    error.value = t('auth.confirmMissing')
    showResend.value = true
    return
  }

  busy.value = true
  try {
    await identity('/account/confirm-email', {
      method: 'POST',
      body: JSON.stringify({ userId, token }),
    })
    message.value = t('auth.confirmSuccess')
  } catch (e: any) {
    error.value = e.message || t('auth.confirmFailed')
    showResend.value = true
  } finally {
    busy.value = false
  }
})

const canResend = computed(() => form.email.trim().includes('@') && !!captchaToken.value && !busy.value)

async function resend() {
  resendNote.value = ''
  error.value = ''
  if (!canResend.value) {
    error.value = t('auth.captchaRequired')
    return
  }
  busy.value = true
  try {
    const data = await identity<{ message: string }>('/account/resend-confirmation', {
      method: 'POST',
      body: JSON.stringify({
        email: form.email.trim(),
        captchaToken: captchaToken.value,
      }),
    })
    resendNote.value = data.message || t('auth.resendSent')
    message.value = ''
  } catch (e: any) {
    error.value = e.message || t('auth.confirmFailed')
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <div class="wsp-panel auth-card wsp-stack">
    <h1>{{ t('auth.confirmTitle') }}</h1>
    <p v-if="busy && !message && !error" class="wsp-muted">{{ t('auth.confirmWorking') }}</p>
    <p v-if="message" class="wsp-ok">{{ message }}</p>
    <p v-if="error" class="wsp-err">{{ error }}</p>
    <p v-if="resendNote" class="wsp-ok">{{ resendNote }}</p>

    <form v-if="showResend" class="wsp-stack resend" @submit.prevent="resend">
      <p class="wsp-muted">{{ t('auth.resendLead') }}</p>
      <label class="wsp-label">{{ t('auth.email') }}
        <input v-model="form.email" class="wsp-input" type="email" required autocomplete="email" />
      </label>
      <div v-if="siteKey" class="cf-turnstile" :data-sitekey="siteKey" :data-callback="callbackName" />
      <button class="wsp-btn" type="submit" :disabled="!canResend">{{ t('auth.resendConfirm') }}</button>
    </form>

    <router-link class="wsp-btn" to="/login">{{ t('nav.login') }}</router-link>
  </div>
</template>

<style scoped>
.auth-card { max-width: 440px; margin: 1rem auto; }
h1 { margin: 0; font-size: 1.6rem; }
.resend { margin-top: .35rem; }
</style>
