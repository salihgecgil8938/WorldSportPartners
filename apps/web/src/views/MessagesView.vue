<script setup lang="ts">
import { computed, nextTick, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'
import ConsentChecks from '../components/ConsentChecks.vue'
import Pager from '../components/Pager.vue'

const { t } = useI18n()

type Conversation = {
  partnerRequestId: string
  sport: { id: string; name: string }
  partner: { id: string; displayName: string; overallRating: number; ratingCount: number }
  unreadCount: number
  lastMessageAt: string | null
  lastPreview: string | null
  lastSenderProfileId: string | null
  activityAt: string
}

const conversations = ref<Conversation[]>([])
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
const panelOpen = ref(true)
const partnerQuery = ref('')
const streamEl = ref<HTMLElement | null>(null)
const loadingThread = ref(false)

const filteredConversations = computed(() => {
  const q = partnerQuery.value.trim().toLocaleLowerCase('tr')
  if (!q) return conversations.value
  // Name-only search (sport label is shared across all rows).
  return conversations.value.filter((c) =>
    c.partner.displayName.toLocaleLowerCase('tr').includes(q),
  )
})

const active = computed(() =>
  conversations.value.find((c) => c.partnerRequestId === selected.value) || null,
)

onMounted(async () => {
  try {
    const me = await api<any>('/api/profiles/me')
    myProfileId.value = me.id
    needsConsent.value = !me.consents?.messagingPage
  } catch (e: any) {
    error.value = e?.message || t('messages.pick')
    return
  }
  if (!needsConsent.value) {
    try {
      await loadConversations({ autoSelect: true })
    } catch (e: any) {
      error.value = e.message
    }
  }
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
    await loadConversations({ autoSelect: true })
  } catch (e: any) {
    error.value = e.message
  } finally {
    consentLoading.value = false
  }
}

async function loadConversations(opts?: { autoSelect?: boolean; keepSelection?: boolean }) {
  const data = await api<{ items: Conversation[] }>('/api/messages/conversations')
  conversations.value = data.items || []
  if (opts?.autoSelect) {
    // Server already sorts unread-first then newest; pick that head.
    const pick =
      conversations.value.find((c) => c.unreadCount > 0) ||
      conversations.value[0]
    selected.value = pick?.partnerRequestId || ''
    // Mobile: close drawer after auto-select; desktop CSS keeps the sidebar open.
    if (selected.value && typeof window !== 'undefined' && window.matchMedia('(max-width: 899px)').matches) {
      panelOpen.value = false
    }
  } else if (opts?.keepSelection && selected.value) {
    if (!conversations.value.some((c) => c.partnerRequestId === selected.value)) {
      selected.value = conversations.value[0]?.partnerRequestId || ''
    }
  }
}

async function loadMessages() {
  if (!selected.value) {
    messages.value = []
    total.value = 0
    totalPages.value = 0
    return
  }
  const requestId = selected.value
  const requestPage = page.value
  const requestPageSize = pageSize.value
  loadingThread.value = true
  try {
    const params = new URLSearchParams({
      partnerRequestId: requestId,
      page: String(requestPage),
      pageSize: String(requestPageSize),
    })
    const data = await api<any>(`/api/messages?${params}`)
    // Ignore stale responses after the user switched conversations.
    if (selected.value !== requestId) return
    messages.value = data.items || []
    total.value = data.total || 0
    totalPages.value = data.totalPages || 0
    if (data.page) page.value = data.page
    if (data.pageSize) pageSize.value = data.pageSize

    // Opening the thread marks inbound as read — refresh sidebar badges.
    const conv = conversations.value.find((c) => c.partnerRequestId === requestId)
    if (conv && conv.unreadCount > 0) {
      conv.unreadCount = 0
      conversations.value = [...conversations.value].sort((a, b) => {
        if ((a.unreadCount > 0) !== (b.unreadCount > 0)) return a.unreadCount > 0 ? -1 : 1
        return new Date(b.activityAt).getTime() - new Date(a.activityAt).getTime()
      })
    }
    await nextTick()
    if (selected.value === requestId) scrollStreamToBottom()
  } finally {
    if (selected.value === requestId) loadingThread.value = false
  }
}

function scrollStreamToBottom() {
  const el = streamEl.value
  if (el) el.scrollTop = el.scrollHeight
}

watch(selected, async () => {
  page.value = 1
  error.value = ''
  if (needsConsent.value || !selected.value) return
  try {
    await loadMessages()
  } catch (e: any) {
    error.value = e.message
  }
})

function selectConversation(id: string) {
  selected.value = id
  if (typeof window !== 'undefined' && window.matchMedia('(max-width: 899px)').matches) {
    panelOpen.value = false
  }
}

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
  const text = body.value.trim()
  if (!text) return
  if (text.length > 4000) {
    error.value = t('messages.tooLong')
    return
  }
  try {
    await api('/api/messages', {
      method: 'POST',
      body: JSON.stringify({ partnerRequestId: selected.value, body: text }),
    })
    body.value = ''
    page.value = 1
    await loadMessages()
    await loadConversations({ keepSelection: true })
  } catch (e: any) {
    error.value = e.message
  }
}

function formatWhen(iso: string | null | undefined) {
  if (!iso) return ''
  return new Date(iso).toLocaleString()
}

function readLabel(m: any) {
  if (m.senderProfileId !== myProfileId.value) return ''
  return m.isRead ? t('messages.read') : t('messages.sent')
}
</script>

<template>
  <div class="page wsp-stack wsp-rise messages-page">
    <header class="wsp-page-head head-row">
      <div>
        <h1>{{ t('messages.title') }}</h1>
        <p>{{ t('messages.sub') }}</p>
      </div>
      <button
        v-if="!needsConsent"
        class="wsp-btn ghost panel-toggle"
        type="button"
        @click="panelOpen = !panelOpen"
      >
        {{ panelOpen ? t('messages.hidePartners') : t('messages.showPartners') }}
      </button>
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

    <div v-else class="messages-shell" :class="{ 'panel-open': panelOpen }">
      <aside class="partner-panel" :aria-hidden="!panelOpen && undefined">
        <div class="panel-inner">
          <label class="search-wrap">
            <span class="sr-only">{{ t('messages.searchPartners') }}</span>
            <input
              v-model="partnerQuery"
              class="wsp-input"
              type="search"
              :placeholder="t('messages.searchPartners')"
              autocomplete="off"
            />
          </label>

          <ul v-if="filteredConversations.length" class="partner-list" role="listbox">
            <li
              v-for="c in filteredConversations"
              :key="c.partnerRequestId"
              role="option"
              :aria-selected="c.partnerRequestId === selected"
            >
              <button
                type="button"
                class="partner-item"
                :class="{
                  active: c.partnerRequestId === selected,
                  unread: c.unreadCount > 0,
                }"
                @click="selectConversation(c.partnerRequestId)"
              >
                <span class="partner-top">
                  <span class="partner-name">{{ c.partner.displayName }}</span>
                  <span v-if="c.unreadCount > 0" class="unread-badge" :aria-label="t('messages.unreadCount', { n: c.unreadCount })">
                    {{ c.unreadCount > 99 ? '99+' : c.unreadCount }}
                  </span>
                </span>
                <span class="partner-meta">
                  <span class="sport">{{ c.sport.name }}</span>
                  <span v-if="c.lastMessageAt" class="when">{{ formatWhen(c.lastMessageAt) }}</span>
                </span>
                <span v-if="c.lastPreview" class="preview">{{ c.lastPreview }}</span>
              </button>
            </li>
          </ul>
          <p v-else class="wsp-empty panel-empty">{{ t('messages.noPartners') }}</p>
        </div>
      </aside>

      <div
        v-if="panelOpen"
        class="panel-backdrop"
        aria-hidden="true"
        @click="panelOpen = false"
      />

      <section class="thread-area">
        <div v-if="selected && active" class="wsp-panel thread">
          <header class="thread-head">
            <div>
              <h2>{{ active.partner.displayName }}</h2>
              <p class="wsp-muted">{{ active.sport.name }}</p>
            </div>
            <button class="wsp-btn ghost" type="button" @click="panelOpen = true">
              {{ t('messages.changePartner') }}
            </button>
          </header>

          <Pager
            v-if="total > 0"
            :page="page"
            :page-size="pageSize"
            :total-pages="totalPages"
            :total="total"
            @update:page="onPage"
            @update:page-size="onPageSize"
          />

          <div ref="streamEl" class="stream" :aria-busy="loadingThread">
            <div
              v-for="m in messages"
              :key="m.id"
              class="bubble"
              :class="{ mine: m.senderProfileId === myProfileId }"
            >
              <span>{{ m.body }}</span>
              <small>
                {{ formatWhen(m.sentAt) }}
                <template v-if="m.senderProfileId === myProfileId">
                  · {{ readLabel(m) }}
                </template>
              </small>
            </div>
            <p v-if="!messages.length && !loadingThread" class="wsp-muted empty-msg">
              {{ t('messages.emptyThread') }}
            </p>
          </div>

          <form class="composer" @submit.prevent="send">
            <input v-model="body" class="wsp-input" :placeholder="t('messages.placeholder')" required />
            <button class="wsp-btn" type="submit">{{ t('messages.send') }}</button>
          </form>
        </div>
        <p v-else class="wsp-empty">{{ t('messages.pick') }}</p>
      </section>
    </div>

    <p v-if="error" class="wsp-err">{{ error }}</p>
  </div>
</template>

<style scoped>
.messages-page { position: relative; }
.head-row {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 1rem;
  flex-wrap: wrap;
}
.panel-toggle { flex-shrink: 0; }
.consent-gate { max-width: 40rem; gap: .85rem; }
.consent-gate h2 { margin: 0; font-size: 1.2rem; }

.messages-shell {
  position: relative;
  display: grid;
  grid-template-columns: 1fr;
  min-height: min(70vh, 640px);
  gap: 0;
}

.partner-panel {
  position: absolute;
  inset: 0 auto 0 0;
  width: min(22rem, 88vw);
  z-index: 5;
  transform: translateX(-105%);
  transition: transform .28s cubic-bezier(.22, 1, .36, 1);
  pointer-events: none;
}
.messages-shell.panel-open .partner-panel {
  transform: translateX(0);
  pointer-events: auto;
}

.panel-inner {
  height: 100%;
  display: flex;
  flex-direction: column;
  gap: .75rem;
  padding: .9rem;
  background: linear-gradient(165deg, rgba(255,255,255,.97), rgba(232,244,240,.94));
  border: 1px solid rgba(95,158,148,.18);
  border-radius: 16px;
  box-shadow: 0 18px 40px rgba(28, 58, 52, .12);
  overflow: hidden;
}

.panel-backdrop {
  position: absolute;
  inset: 0;
  z-index: 4;
  background: rgba(18, 36, 32, .28);
  border-radius: 16px;
  animation: fade-in .2s ease;
}

.search-wrap { display: block; }
.partner-list {
  list-style: none;
  margin: 0;
  padding: 0;
  overflow: auto;
  flex: 1;
  display: grid;
  gap: .35rem;
  align-content: start;
}
.partner-item {
  width: 100%;
  text-align: left;
  border: 1px solid transparent;
  background: transparent;
  border-radius: 12px;
  padding: .7rem .75rem;
  display: grid;
  gap: .2rem;
  cursor: pointer;
  color: inherit;
  transition: background .15s ease, border-color .15s ease;
}
.partner-item:hover {
  background: rgba(95,158,148,.08);
}
.partner-item.active {
  background: rgba(95,158,148,.14);
  border-color: rgba(95,158,148,.28);
}
.partner-item.unread .partner-name {
  font-weight: 700;
}
.partner-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: .5rem;
}
.partner-name {
  font-size: .98rem;
  letter-spacing: -.01em;
}
.unread-badge {
  min-width: 1.35rem;
  height: 1.35rem;
  padding: 0 .35rem;
  border-radius: 999px;
  background: #c45c48;
  color: #fff;
  font-size: .72rem;
  font-weight: 700;
  display: inline-grid;
  place-items: center;
  line-height: 1;
}
.partner-meta {
  display: flex;
  justify-content: space-between;
  gap: .5rem;
  font-size: .74rem;
  opacity: .62;
}
.preview {
  font-size: .8rem;
  opacity: .72;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}
.panel-empty { margin: 1.5rem .25rem; }

.thread-area { min-width: 0; }
.thread {
  display: grid;
  gap: .85rem;
  min-height: 320px;
  grid-template-rows: auto auto 1fr auto;
}
.thread-head {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: .75rem;
  flex-wrap: wrap;
}
.thread-head h2 {
  margin: 0;
  font-size: 1.15rem;
}
.thread-head p { margin: .15rem 0 0; }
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

.sr-only {
  position: absolute;
  width: 1px;
  height: 1px;
  padding: 0;
  margin: -1px;
  overflow: hidden;
  clip: rect(0, 0, 0, 0);
  border: 0;
}

@keyframes fade-in {
  from { opacity: 0; }
  to { opacity: 1; }
}

@media (min-width: 900px) {
  .messages-shell {
    grid-template-columns: minmax(16rem, 20rem) 1fr;
    gap: 1rem;
  }
  .partner-panel {
    position: relative;
    inset: auto;
    width: auto;
    transform: none !important;
    pointer-events: auto !important;
    z-index: 1;
  }
  .panel-backdrop { display: none; }
  .panel-toggle { display: none; }
  .thread-head .wsp-btn.ghost { display: none; }
}
</style>
