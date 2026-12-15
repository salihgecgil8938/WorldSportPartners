<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'
import Pager from '../components/Pager.vue'

const { t, locale } = useI18n()

type ProfileBrief = {
  id: string
  displayName: string
  isBot?: boolean
  isActive?: boolean
  isAthlete?: boolean
  isCoach?: boolean
}

type Conversation = {
  partnerRequestId: string
  status: string
  intent: string
  sport?: { id: string; name: string } | null
  from?: ProfileBrief | null
  to?: ProfileBrief | null
  messageCount: number
  unreadCount: number
  lastMessageAt?: string | null
  lastPreview?: string | null
  lastSenderProfileId?: string | null
  activityAt: string
}

type ChatRow = {
  id: string
  senderProfileId: string
  senderName: string
  senderIsBot: boolean
  body: string
  sentAt: string
  isRead: boolean
}

const q = ref('')
const page = ref(1)
const pageSize = ref(25)
const total = ref(0)
const totalPages = ref(0)
const conversations = ref<Conversation[]>([])
const loadingList = ref(false)
const loadingThread = ref(false)
const error = ref('')
const selectedId = ref<string | null>(null)
const threadMeta = ref<any | null>(null)
const messages = ref<ChatRow[]>([])
const threadTotal = ref(0)

const selected = computed(() =>
  conversations.value.find((c) => c.partnerRequestId === selectedId.value) || null,
)

function formatWhen(iso?: string | null) {
  if (!iso) return '—'
  try {
    return new Date(iso).toLocaleString(locale.value === 'tr' ? 'tr-TR' : 'en-GB', {
      dateStyle: 'medium',
      timeStyle: 'short',
    })
  } catch {
    return iso
  }
}

function namePair(c: Conversation | null) {
  if (!c) return ''
  const a = c.from?.displayName || '?'
  const b = c.to?.displayName || '?'
  return `${a} ↔ ${b}`
}

function botTag(p?: ProfileBrief | null) {
  return p?.isBot ? ` ${t('messages.bot')}` : ''
}

async function loadConversations() {
  loadingList.value = true
  error.value = ''
  try {
    const params = new URLSearchParams({
      page: String(page.value),
      pageSize: String(pageSize.value),
    })
    if (q.value.trim()) params.set('q', q.value.trim())
    const data = await api<any>(`/api/admin/messages/conversations?${params}`)
    conversations.value = data.items || []
    total.value = data.total || 0
    totalPages.value = data.totalPages || 0
    page.value = data.page || page.value
    if (selectedId.value && !conversations.value.some((c) => c.partnerRequestId === selectedId.value)) {
      // Keep thread open even if filtered out of current page.
    }
  } catch (e: any) {
    error.value = e.message
  } finally {
    loadingList.value = false
  }
}

async function openThread(id: string) {
  selectedId.value = id
  loadingThread.value = true
  error.value = ''
  try {
    const data = await api<any>(`/api/admin/messages?partnerRequestId=${id}&page=1&pageSize=100`)
    threadMeta.value = data.conversation || null
    messages.value = data.items || []
    threadTotal.value = data.total || 0
  } catch (e: any) {
    error.value = e.message
    messages.value = []
    threadMeta.value = null
  } finally {
    loadingThread.value = false
  }
}

function setPage(p: number) {
  if (p === page.value) return
  page.value = p
  loadConversations()
}

function setPageSize(size: number) {
  if (size === pageSize.value) return
  pageSize.value = size
  page.value = 1
  loadConversations()
}

function search() {
  page.value = 1
  loadConversations()
}

onMounted(loadConversations)
watch(q, () => {
  // debounce-ish via Enter / button only
})
</script>

<template>
  <div>
    <header class="adm-page-head">
      <h1>{{ t('messages.title') }}</h1>
      <p class="adm-muted">{{ t('messages.sub') }}</p>
    </header>

    <div class="layout">
      <aside class="adm-panel list-panel">
        <form class="search" @submit.prevent="search">
          <input
            v-model="q"
            class="adm-input"
            type="search"
            :placeholder="t('messages.search')"
            autocomplete="off"
          />
          <button class="adm-btn" type="submit">{{ t('messages.searchBtn') }}</button>
        </form>
        <Pager
          :page="page"
          :page-size="pageSize"
          :total-pages="totalPages"
          :total="total"
          @update:page="setPage"
          @update:page-size="setPageSize"
        />
        <p v-if="loadingList" class="adm-muted">{{ t('common.loading') }}</p>
        <ul class="threads">
          <li
            v-for="c in conversations"
            :key="c.partnerRequestId"
            :class="{ on: c.partnerRequestId === selectedId }"
          >
            <button type="button" class="thread" @click="openThread(c.partnerRequestId)">
              <div class="row">
                <strong>{{ namePair(c) }}</strong>
                <span class="adm-muted when">{{ formatWhen(c.lastMessageAt || c.activityAt) }}</span>
              </div>
              <div class="meta adm-muted">
                <span v-if="c.sport">{{ c.sport.name }}</span>
                <span>{{ t('messages.count', { n: c.messageCount }) }}</span>
                <span v-if="c.unreadCount" class="adm-chip">{{ t('messages.unread', { n: c.unreadCount }) }}</span>
                <span v-if="c.from?.isBot || c.to?.isBot" class="adm-chip">{{ t('messages.hasBot') }}</span>
              </div>
              <p class="preview">{{ c.lastPreview || t('messages.noPreview') }}</p>
            </button>
          </li>
          <li v-if="!conversations.length && !loadingList" class="adm-muted empty">
            {{ t('common.empty') }}
          </li>
        </ul>
      </aside>

      <section class="adm-panel thread-panel">
        <p v-if="error" class="err">{{ error }}</p>
        <template v-if="selectedId && threadMeta">
          <header class="thread-head">
            <div>
              <h2>{{ namePair(selected) }}</h2>
              <p class="adm-muted">
                {{ threadMeta.sport?.name }}
                · {{ t('messages.from') }}: {{ threadMeta.from?.displayName }}{{ botTag(threadMeta.from) }}
                · {{ t('messages.to') }}: {{ threadMeta.to?.displayName }}{{ botTag(threadMeta.to) }}
                · {{ t('messages.count', { n: threadTotal }) }}
              </p>
            </div>
            <button class="adm-btn ghost" type="button" :disabled="loadingThread" @click="openThread(selectedId)">
              {{ t('messages.refresh') }}
            </button>
          </header>
          <p v-if="threadMeta.requestMessage" class="request-note adm-muted">
            {{ t('messages.requestNote') }}: {{ threadMeta.requestMessage }}
          </p>
          <div v-if="loadingThread" class="adm-muted">{{ t('common.loading') }}</div>
          <ol v-else class="msgs">
            <li v-for="m in messages" :key="m.id" class="msg" :class="{ unread: !m.isRead }">
              <div class="msg-head">
                <strong>{{ m.senderName || m.senderProfileId }}</strong>
                <span v-if="m.senderIsBot" class="adm-chip">{{ t('messages.bot') }}</span>
                <span class="adm-muted">{{ formatWhen(m.sentAt) }}</span>
                <span class="adm-chip" :class="{ off: m.isRead }">
                  {{ m.isRead ? t('messages.read') : t('messages.unreadLabel') }}
                </span>
              </div>
              <p class="body">{{ m.body }}</p>
            </li>
            <li v-if="!messages.length" class="adm-muted">{{ t('common.empty') }}</li>
          </ol>
        </template>
        <p v-else class="adm-muted pick">{{ t('messages.pick') }}</p>
      </section>
    </div>
  </div>
</template>

<style scoped>
.layout {
  display: grid;
  grid-template-columns: minmax(280px, 0.95fr) minmax(0, 1.35fr);
  gap: 1rem;
  align-items: start;
}
.list-panel, .thread-panel { min-height: 70vh; }
.search { display: flex; gap: .5rem; margin-bottom: .75rem; }
.search .adm-input { flex: 1; }
.threads { list-style: none; margin: .75rem 0 0; padding: 0; display: grid; gap: .35rem; }
.thread {
  width: 100%; text-align: left; border: 1px solid rgba(40, 60, 70, .12);
  background: #fff; border-radius: 10px; padding: .7rem .8rem; cursor: pointer;
}
.threads li.on .thread, .thread:hover { border-color: rgba(79, 143, 133, .55); background: rgba(215, 239, 232, .35); }
.row { display: flex; justify-content: space-between; gap: .5rem; align-items: baseline; }
.when { font-size: .78rem; white-space: nowrap; }
.meta { display: flex; flex-wrap: wrap; gap: .4rem .65rem; font-size: .8rem; margin-top: .25rem; }
.preview {
  margin: .35rem 0 0; font-size: .88rem; color: #445;
  display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; overflow: hidden;
}
.empty, .pick { padding: 1rem 0; }
.thread-head { display: flex; justify-content: space-between; gap: .75rem; align-items: flex-start; }
.thread-head h2 { margin: 0 0 .25rem; font-size: 1.15rem; }
.request-note { margin: .5rem 0 1rem; font-size: .9rem; }
.msgs { list-style: none; margin: 0; padding: 0; display: grid; gap: .65rem; }
.msg {
  border: 1px solid rgba(40, 60, 70, .1); border-radius: 10px;
  padding: .65rem .8rem; background: #fbfcfd;
}
.msg.unread { background: rgba(215, 239, 232, .4); }
.msg-head { display: flex; flex-wrap: wrap; gap: .4rem .65rem; align-items: center; margin-bottom: .35rem; }
.body { margin: 0; white-space: pre-wrap; line-height: 1.5; }
.err { color: #b84d5c; }
@media (max-width: 900px) {
  .layout { grid-template-columns: 1fr; }
  .list-panel, .thread-panel { min-height: auto; }
}
</style>
