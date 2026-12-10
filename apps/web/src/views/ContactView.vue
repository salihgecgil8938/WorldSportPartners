<script setup lang="ts">
import { computed, onMounted, reactive, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'
import { useAuthStore } from '../stores/auth'
import { useTurnstile } from '../composables/useTurnstile'

const { t } = useI18n()
const auth = useAuthStore()
const modalOpen = ref(false)
const saving = ref(false)
const error = ref('')
const success = ref('')
const { siteKey, captchaToken, callbackName } = useTurnstile('onContactTurnstile')

const form = reactive({
  kind: 'Request',
  fullName: '',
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

async function prefillFromProfile() {
  if (!auth.isAuthenticated) {
    form.email = auth.email || ''
    return
  }
  try {
    const me = await api<any>('/api/profiles/me')
    form.fullName = me.displayName || form.fullName
    form.email = me.email || auth.email || form.email
  } catch {
    form.email = auth.email || form.email
  }
}

async function openModal() {
  error.value = ''
  success.value = ''
  captchaToken.value = siteKey.value ? '' : captchaToken.value || 'dev-bypass'
  await prefillFromProfile()
  modalOpen.value = true
}

function closeModal() {
  modalOpen.value = false
}

watch(modalOpen, (open) => {
  if (!open) return
  // Remount Turnstile widget after dialog opens.
  captchaToken.value = siteKey.value ? '' : 'dev-bypass'
})

async function submit() {
  error.value = ''
  success.value = ''
  if (!form.fullName.trim() || form.fullName.trim().length < 2) {
    error.value = t('contact.nameRequired')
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
        fullName: form.fullName.trim(),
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
    setTimeout(() => closeModal(), 1200)
  } catch (e: any) {
    error.value = e.message
  } finally {
    saving.value = false
  }
}

onMounted(() => {
  if (auth.isAuthenticated) prefillFromProfile()
})
</script>

<template>
  <div class="contact">
    <section class="hero wsp-rise">
      <p class="eyebrow">{{ t('brand') }}</p>
      <h1>{{ t('contact.title') }}</h1>
      <p class="lead">{{ t('contact.lead') }}</p>
      <button class="wsp-btn" type="button" @click="openModal">{{ t('contact.openForm') }}</button>
    </section>

    <section class="ig wsp-panel wsp-rise" aria-label="Instagram">
      <div class="ig-copy">
        <p class="ig-kicker">Instagram</p>
        <h2>{{ t('contact.igTitle') }}</h2>
        <p class="wsp-muted">{{ t('contact.igLead') }}</p>
        <a
          class="ig-link"
          href="https://www.instagram.com/masatenisicamiasi/"
          target="_blank"
          rel="noopener noreferrer"
        >
          @masatenisicamiasi
        </a>
        <a
          class="wsp-btn ghost"
          href="https://www.instagram.com/masatenisicamiasi/"
          target="_blank"
          rel="noopener noreferrer"
        >{{ t('contact.igCta') }}</a>
      </div>
      <a
        class="ig-card"
        href="https://www.instagram.com/masatenisicamiasi/"
        target="_blank"
        rel="noopener noreferrer"
        :aria-label="t('contact.igCta')"
      >
        <span class="ig-glyph" aria-hidden="true">
          <svg viewBox="0 0 64 64" width="72" height="72" fill="none">
            <rect x="8" y="8" width="48" height="48" rx="14" stroke="currentColor" stroke-width="3"/>
            <circle cx="32" cy="32" r="12" stroke="currentColor" stroke-width="3"/>
            <circle cx="45" cy="19" r="3.2" fill="currentColor"/>
          </svg>
        </span>
        <strong>@masatenisicamiasi</strong>
        <span>{{ t('contact.igFollow') }}</span>
      </a>
    </section>

    <section class="topics wsp-rise">
      <article>
        <h3>{{ t('contact.topicAds') }}</h3>
        <p>{{ t('contact.topicAdsBody') }}</p>
      </article>
      <article>
        <h3>{{ t('contact.topicPartner') }}</h3>
        <p>{{ t('contact.topicPartnerBody') }}</p>
      </article>
      <article>
        <h3>{{ t('contact.topicCoach') }}</h3>
        <p>{{ t('contact.topicCoachBody') }}</p>
      </article>
    </section>

    <div v-if="modalOpen" class="modal-backdrop" @click.self="closeModal">
      <div class="modal" role="dialog" aria-modal="true" :aria-label="t('contact.formTitle')">
        <header class="modal-head">
          <h2>{{ t('contact.formTitle') }}</h2>
          <button class="close" type="button" @click="closeModal">×</button>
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
          <label>{{ t('contact.fullName') }}
            <input v-model="form.fullName" class="wsp-input" required autocomplete="name" />
          </label>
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
          <div
            v-if="siteKey && modalOpen"
            :key="`ts-${modalOpen}`"
            class="cf-turnstile"
            :data-sitekey="siteKey"
            :data-callback="callbackName"
          />
          <div class="actions">
            <button class="wsp-btn" type="submit" :disabled="saving">{{ t('contact.send') }}</button>
            <button class="wsp-btn ghost" type="button" @click="closeModal">{{ t('contact.cancel') }}</button>
          </div>
        </form>
      </div>
    </div>
  </div>
</template>

<style scoped>
.contact {
  display: grid;
  gap: 1.4rem;
  padding: clamp(1.4rem, 3vw, 2.2rem) clamp(1.15rem, 3vw, 1.6rem) 2.75rem;
  max-width: 980px;
  margin: 0 auto;
}
.hero { display: grid; gap: .7rem; }
.eyebrow {
  margin: 0;
  font-size: .85rem;
  font-weight: 600;
  letter-spacing: .04em;
  text-transform: uppercase;
  color: var(--wsp-accent-strong);
}
h1 {
  margin: 0;
  font-family: var(--font-display);
  font-size: clamp(1.8rem, 4vw, 2.6rem);
  line-height: 1.1;
}
.lead { margin: 0; max-width: 38rem; color: var(--wsp-muted); line-height: 1.65; }
.ig {
  display: grid;
  grid-template-columns: 1.2fr .8fr;
  gap: 1.2rem;
  align-items: center;
  padding: 1.25rem 1.3rem;
}
.ig-kicker {
  margin: 0 0 .35rem;
  font-size: .78rem;
  font-weight: 700;
  letter-spacing: .08em;
  text-transform: uppercase;
  color: var(--wsp-accent-strong);
}
.ig-copy { display: grid; gap: .65rem; justify-items: start; }
.ig-copy h2 { margin: 0; font-size: 1.35rem; }
.ig-link {
  color: var(--wsp-ink);
  font-weight: 700;
  text-decoration: none;
  font-size: 1.05rem;
}
.ig-link:hover { color: var(--wsp-accent-strong); }
.ig-card {
  display: grid;
  place-items: center;
  gap: .45rem;
  text-decoration: none;
  color: #16352f;
  min-height: 180px;
  border-radius: 18px;
  padding: 1.2rem;
  background:
    radial-gradient(circle at 20% 20%, rgba(255,255,255,.55), transparent 45%),
    linear-gradient(145deg, #f7d6c8, #c6ebe3 45%, #7eb8b0);
  border: 1px solid rgba(95,158,148,.18);
  box-shadow: var(--wsp-shadow-sm);
  transition: transform .2s var(--ease-out);
}
.ig-card:hover { transform: translateY(-3px); }
.ig-glyph { color: #1e3a4a; }
.ig-card strong { font-size: 1.05rem; }
.ig-card span { font-size: .9rem; color: #2f4f48; }
.topics {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: .85rem;
}
.topics article {
  padding: 1rem .95rem;
  border-radius: 14px;
  background: rgba(255,255,255,.72);
  border: 1px solid rgba(95,158,148,.12);
}
.topics h3 { margin: 0 0 .4rem; font-size: 1rem; }
.topics p { margin: 0; color: var(--wsp-muted); font-size: .92rem; line-height: 1.55; }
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
.form .full { grid-column: 1 / -1; }
.wsp-input {
  border: 1px solid rgba(95,158,148,.22);
  border-radius: 10px;
  padding: .6rem .7rem;
  font: inherit;
  background: #fff;
}
.actions { display: flex; flex-wrap: wrap; gap: .5rem; margin-top: .35rem; }
.err { color: #b84d5c; margin: 0; }
.ok { color: #2f7a5d; margin: 0; }
@media (max-width: 820px) {
  .ig { grid-template-columns: 1fr; }
  .topics { grid-template-columns: 1fr; }
}
</style>
