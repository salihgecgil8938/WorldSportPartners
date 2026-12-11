<script setup lang="ts">
import { computed, nextTick, reactive, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'
import { useAuthStore } from '../stores/auth'
import { useTurnstile } from '../composables/useTurnstile'

const props = defineProps<{ open: boolean }>()
const emit = defineEmits<{ 'update:open': [boolean] }>()

const { t } = useI18n()
const auth = useAuthStore()
const saving = ref(false)
const error = ref('')
const success = ref('')
const captchaEl = ref<HTMLElement | null>(null)
const { siteKey, captchaToken, renderInto, resetWidget } = useTurnstile('onContactTurnstile')

const form = reactive({
  kind: 'Request',
  firstName: '',
  lastName: '',
  email: '',
  phone: '',
  subject: '',
  message: '',
})

const kinds = computed(() => [
  { value: 'Advertising', label: t('contact.kindAdvertising') },
  { value: 'Request', label: t('contact.kindRequest') },
  { value: 'Partnership', label: t('contact.kindPartnership') },
  { value: 'Coach', label: t('contact.kindCoach') },
  { value: 'Other', label: t('contact.kindOther') },
])

function splitDisplayName(name: string) {
  const parts = name.trim().split(/\s+/).filter(Boolean)
  if (parts.length === 0) return { firstName: '', lastName: '' }
  if (parts.length === 1) return { firstName: parts[0], lastName: '' }
  return { firstName: parts[0], lastName: parts.slice(1).join(' ') }
}

async function prefillFromProfile() {
  form.email = auth.email || form.email
  if (!auth.isAuthenticated) return
  try {
    const me = await api<any>('/api/profiles/me')
    const split = splitDisplayName(me.displayName || '')
    if (!form.firstName) form.firstName = split.firstName
    if (!form.lastName) form.lastName = split.lastName
    form.email = me.email || auth.email || form.email
  } catch {
    /* keep current */
  }
}

function close() {
  emit('update:open', false)
}

async function mountCaptcha() {
  captchaToken.value = ''
  await nextTick()
  // Wait a tick for siteKey if still loading.
  if (!siteKey.value) {
    for (let i = 0; i < 20 && !siteKey.value; i++) {
      await new Promise((r) => setTimeout(r, 100))
    }
  }
  if (!siteKey.value) return
  await nextTick()
  await renderInto(captchaEl.value)
}

watch(
  () => props.open,
  async (open) => {
    if (!open) return
    error.value = ''
    success.value = ''
    await prefillFromProfile()
    await mountCaptcha()
  },
)

watch(siteKey, async (key) => {
  if (props.open && key) await mountCaptcha()
})

async function submit() {
  error.value = ''
  success.value = ''
  if (!form.firstName.trim()) {
    error.value = t('contact.firstNameRequired')
    return
  }
  if (!form.lastName.trim()) {
    error.value = t('contact.lastNameRequired')
    return
  }
  if (!form.email.trim().includes('@')) {
    error.value = t('contact.emailRequired')
    return
  }
  if (form.subject.trim().length < 3) {
    error.value = t('contact.subjectMin')
    return
  }
  if (form.message.trim().length < 10) {
    error.value = t('contact.messageMin')
    return
  }
  if (!siteKey.value) {
    error.value = t('auth.captchaUnavailable')
    return
  }
  if (!captchaToken.value) {
    error.value = t('auth.captchaRequired')
    return
  }

  saving.value = true
  try {
    await api('/api/contact', {
      method: 'POST',
      body: JSON.stringify({
        kind: form.kind,
        firstName: form.firstName.trim(),
        lastName: form.lastName.trim(),
        email: form.email.trim(),
        phone: form.phone.trim() || null,
        subject: form.subject.trim(),
        message: form.message.trim(),
        captchaToken: captchaToken.value,
      }),
    })
    success.value = t('contact.sent')
    form.subject = ''
    form.message = ''
    form.phone = ''
    captchaToken.value = ''
    setTimeout(() => close(), 1100)
  } catch (e: any) {
    error.value = e.message
    resetWidget()
    await mountCaptcha()
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div v-if="open" class="modal-backdrop" @click.self="close">
    <div class="modal" role="dialog" aria-modal="true" :aria-label="t('contact.formTitle')">
      <header class="modal-head">
        <h2>{{ t('contact.formTitle') }}</h2>
        <button class="close" type="button" @click="close">×</button>
      </header>
      <p class="wsp-muted form-lead">{{ t('contact.formLead') }}</p>
      <p v-if="error" class="err">{{ error }}</p>
      <p v-if="success" class="ok">{{ success }}</p>
      <form class="form" @submit.prevent="submit">
        <label>{{ t('contact.kind') }}
          <select v-model="form.kind" class="wsp-input">
            <option v-for="k in kinds" :key="k.value" :value="k.value">{{ k.label }}</option>
          </select>
        </label>
        <div class="row2">
          <label>{{ t('contact.firstName') }}
            <input v-model="form.firstName" class="wsp-input" required autocomplete="given-name" />
          </label>
          <label>{{ t('contact.lastName') }}
            <input v-model="form.lastName" class="wsp-input" required autocomplete="family-name" />
          </label>
        </div>
        <label>{{ t('contact.email') }}
          <input v-model="form.email" class="wsp-input" type="email" required autocomplete="email" />
        </label>
        <label>{{ t('contact.phone') }}
          <input v-model="form.phone" class="wsp-input" type="tel" autocomplete="tel" />
        </label>
        <label>{{ t('contact.subject') }}
          <input v-model="form.subject" class="wsp-input" required />
        </label>
        <label class="full">{{ t('contact.message') }}
          <textarea v-model="form.message" class="wsp-input" rows="5" required />
        </label>
        <div v-if="siteKey" ref="captchaEl" class="captcha-slot" />
        <p v-else class="err">{{ t('auth.captchaUnavailable') }}</p>
        <div class="actions">
          <button class="wsp-btn" type="submit" :disabled="saving || !siteKey">{{ t('contact.send') }}</button>
          <button class="wsp-btn ghost" type="button" @click="close">{{ t('contact.cancel') }}</button>
        </div>
      </form>
    </div>
  </div>
</template>

<style scoped>
.modal-backdrop {
  position: fixed; inset: 0; z-index: 50;
  background: rgba(20, 28, 26, .45);
  display: grid; place-items: center;
  padding: 1rem;
}
.modal {
  width: min(560px, 100%);
  max-height: 92vh;
  overflow: auto;
  background: #fff;
  border-radius: 16px;
  padding: 1.15rem 1.25rem 1.35rem;
  box-shadow: 0 18px 48px rgba(0,0,0,.18);
}
.modal-head { display: flex; justify-content: space-between; align-items: center; gap: .5rem; }
.modal-head h2 { margin: 0; font-size: 1.2rem; }
.close {
  border: 0; background: transparent; font-size: 1.5rem; line-height: 1; cursor: pointer; color: var(--wsp-muted);
}
.form-lead { margin: .35rem 0 .85rem; }
.form { display: grid; gap: .7rem; }
.form label { display: grid; gap: .3rem; font-size: .88rem; }
.row2 { display: grid; grid-template-columns: 1fr 1fr; gap: .7rem; }
.form .full { grid-column: 1 / -1; }
.wsp-input {
  border: 1px solid rgba(95,158,148,.22);
  border-radius: 10px;
  padding: .6rem .7rem;
  font: inherit;
  background: #fff;
}
.captcha-slot { min-height: 65px; }
.actions { display: flex; flex-wrap: wrap; gap: .5rem; margin-top: .35rem; }
.err { color: #b84d5c; margin: 0; }
.ok { color: #2f7a5d; margin: 0; }
@media (max-width: 520px) {
  .row2 { grid-template-columns: 1fr; }
}
</style>
