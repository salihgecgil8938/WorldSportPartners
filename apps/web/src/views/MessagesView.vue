<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'
import ConsentChecks from '../components/ConsentChecks.vue'
import Pager from '../components/Pager.vue'
import SearchableSelect from '../components/SearchableSelect.vue'

const { t } = useI18n()
const partnerships = ref<any[]>([])
const selected = ref('')
const messages = ref<any[]>([])
const page = ref(1)
const pageSize = ref(50)
const total = ref(0)
const totalPages = ref(0)
const body = ref('')
const myProfileId = ref('')
const error = ref('')
const needsConsent = ref(true)
const acceptPrivacy = ref(false)
const acceptMessaging = ref(false)
const consentLoading = ref(false)

onMounted(async () => {
  try {
    const me = await api<any>('/api/profiles/me')
    myProfileId.value = me.id
    needsConsent.value = !me.consents?.messagingPage
  } catch { /* */ }
  const data = await api<any>('/api/partners/requests?status=Accepted&page=1&pageSize=100')
  partnerships.value = data.items || []
})

async function acceptConsents() {
  error.value = ''
  if (!acceptPrivacy.value || !acceptMessaging.value) {
    error.value = t('consent.required')
    return
  }
  consentLoading.value = true
  try {
    await api('/api/profiles/me/consents', {
      method: 'POST',
      body: JSON.stringify({
        acceptPrivacy: acceptPrivacy.value,
        acceptMessagingRules: acceptMessaging.value,
      }),
    })
    needsConsent.value = false
  } catch (e: any) {
    error.value = e.message
  } finally {
    consentLoading.value = false
  }
}

async function loadMessages() {
  if (!selected.value) {
    messages.value = []
    total.value = 0
    totalPages.value = 0
    return
  }
  const params = new URLSearchParams({
    partnerRequestId: selected.value,
    page: String(page.value),
    pageSize: String(pageSize.value),
  })
  const data = await api<any>(`/api/messages?${params}`)
  messages.value = data.items || []
  total.value = data.total || 0
  totalPages.value = data.totalPages || 0
  if (data.page) page.value = data.page
  if (data.pageSize) pageSize.value = data.pageSize
}

watch(selected, async () => {
  page.value = 1
  error.value = ''
  if (needsConsent.value) return
  try {
    await loadMessages()
  } catch (e: any) {
    error.value = e.message
  }
})

function onPage(p: number) {
  page.value = p
  loadMessages().catch((e: any) => { error.value = e.message })
}

function onPageSize(size: number) {
  if (size === pageSize.value) return
  pageSize.value = size
  page.value = 1
  loadMessages().catch((e: any) => { error.value = e.message })
}

async function send() {
  error.value = ''
  try {
    await api('/api/messages', {
      method: 'POST',
      body: JSON.stringify({ partnerRequestId: selected.value, body: body.value }),
    })
    body.value = ''
    page.value = 1
    await loadMessages()
  } catch (e: any) {
    error.value = e.message
  }
}

const label = (r: any) => {
  const other = r.from.id === myProfileId.value ? r.to.displayName : r.from.displayName
  return `${other} · ${r.sport.name}`
}

const partnershipOptions = computed(() =>
  partnerships.value.map((p) => ({ label: label(p), value: p.id })),
)
</script>

<template>
  <div class="page wsp-stack wsp-rise">
    <header class="wsp-page-head">
      <h1>{{ t('messages.title') }}</h1>
      <p>{{ t('messages.sub') }}</p>
    </header>

    <section v-if="needsConsent" class="wsp-panel consent-gate wsp-stack">
      <h2>{{ t('consent.messagesGateTitle') }}</h2>
      <p class="wsp-muted">{{ t('consent.messagesGateLead') }}</p>
      <ConsentChecks
        :privacy="acceptPrivacy"
        :messaging="acceptMessaging"
        @update:privacy="acceptPrivacy = $event"
        @update:messaging="acceptMessaging = $event"
      />
      <button class="wsp-btn" type="button" :disabled="consentLoading" @click="acceptConsents">
        {{ t('consent.continue') }}
      </button>
    </section>

    <template v-else>
      <SearchableSelect
        v-model="selected"
        input-class="pick"
        :options="partnershipOptions"
        :placeholder="t('messages.pick')"
        show-clear
      />
      <div v-if="selected" class="wsp-panel thread">
        <Pager
          v-if="total > 0"
          :page="page"
          :page-size="pageSize"
          :total-pages="totalPages"
          :total="total"
          @update:page="onPage"
          @update:page-size="onPageSize"
        />
        <div class="stream">
          <div
            v-for="m in messages"
            :key="m.id"
            class="bubble"
            :class="{ mine: m.senderProfileId === myProfileId }"
          >
            <span>{{ m.body }}</span>
            <small>{{ new Date(m.sentAt).toLocaleString() }}</small>
          </div>
          <p v-if="!messages.length" class="wsp-muted empty-msg">{{ t('messages.placeholder') }}</p>
        </div>
        <form class="composer" @submit.prevent="send">
          <input v-model="body" class="wsp-input" :placeholder="t('messages.placeholder')" required />
          <button class="wsp-btn" type="submit">{{ t('messages.send') }}</button>
        </form>
      </div>
      <p v-else class="wsp-empty">{{ t('messages.pick') }}</p>
    </template>
    <p v-if="error" class="wsp-err">{{ error }}</p>
  </div>
</template>

<style scoped>
:deep(.pick.p-select) { max-width: 440px; }
.consent-gate { max-width: 40rem; gap: .85rem; }
.consent-gate h2 { margin: 0; font-size: 1.2rem; }
.thread {
  display: grid;
  gap: .85rem;
  min-height: 320px;
  grid-template-rows: auto 1fr auto;
}
.stream {
  display: grid;
  gap: .55rem;
  align-content: start;
  max-height: 420px;
  overflow: auto;
  padding-right: .2rem;
}
.bubble {
  background: rgba(255,255,255,.8);
  border: 1px solid rgba(95,158,148,.14);
  padding: .8rem 1rem;
  border-radius: 14px 14px 14px 6px;
  max-width: min(82%, 36rem);
  display: grid;
  gap: .25rem;
  box-shadow: var(--wsp-shadow-sm);
}
.bubble.mine {
  justify-self: end;
  background: linear-gradient(160deg, rgba(215,239,232,.95), rgba(255,255,255,.75));
  border: 1px solid rgba(95,158,148,.22);
  border-radius: 14px 14px 6px 14px;
}
.bubble small { opacity: .58; font-size: .74rem; }
.empty-msg { margin: 1rem 0; text-align: center; }
.composer {
  display: flex;
  gap: .55rem;
  padding-top: .35rem;
  border-top: 1px solid rgba(95,158,148,.12);
}
.composer .wsp-input { flex: 1; }
</style>
