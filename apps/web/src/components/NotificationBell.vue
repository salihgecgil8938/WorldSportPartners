<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { api } from '../api/client'
import { useAuthStore } from '../stores/auth'

const { t, locale } = useI18n()
const auth = useAuthStore()
const router = useRouter()

const open = ref(false)
const items = ref<any[]>([])
const unread = ref(0)
const loading = ref(false)
const error = ref('')
const rootEl = ref<HTMLElement | null>(null)
let timer: number | undefined

const badge = computed(() => (unread.value > 99 ? '99+' : String(unread.value)))

async function refreshCount() {
  if (!auth.isAuthenticated) {
    unread.value = 0
    return
  }
  try {
    const data = await api<{ count: number }>('/api/notifications/unread-count')
    unread.value = data.count || 0
  } catch {
    /* keep last */
  }
}

async function loadList() {
  if (!auth.isAuthenticated) return
  loading.value = true
  error.value = ''
  try {
    const data = await api<any>('/api/notifications?page=1&pageSize=25')
    items.value = data.items || []
    if (typeof data.unreadCount === 'number') unread.value = data.unreadCount
  } catch (e: any) {
    error.value = e.message
  } finally {
    loading.value = false
  }
}

async function toggle() {
  open.value = !open.value
  if (open.value) await loadList()
}

async function markOne(n: any) {
  if (n.isRead) {
    if (n.href) router.push(n.href)
    open.value = false
    return
  }
  try {
    await api(`/api/notifications/${n.id}/read`, { method: 'POST', body: '{}' })
    n.isRead = true
    unread.value = Math.max(0, unread.value - 1)
    if (n.href) {
      open.value = false
      router.push(n.href)
    }
  } catch (e: any) {
    error.value = e.message
  }
}

async function markAll() {
  try {
    await api('/api/notifications/read-all', { method: 'POST', body: '{}' })
    items.value.forEach((n) => { n.isRead = true })
    unread.value = 0
  } catch (e: any) {
    error.value = e.message
  }
}

function kindLabel(kind: string | number) {
  const s = String(kind)
  if (s === '0' || s === 'PartnerRequest') return t('notifications.kinds.request')
  if (s === '1' || s === 'Message') return t('notifications.kinds.message')
  return t('notifications.kinds.admin')
}

function formatTime(iso: string) {
  try {
    return new Date(iso).toLocaleString(locale.value === 'tr' ? 'tr-TR' : 'en-GB', {
      day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit',
    })
  } catch {
    return iso
  }
}

function onDocClick(ev: MouseEvent) {
  if (!open.value || !rootEl.value) return
  if (!rootEl.value.contains(ev.target as Node)) open.value = false
}

watch(() => auth.isAuthenticated, (ok) => {
  if (ok) refreshCount()
  else {
    unread.value = 0
    items.value = []
    open.value = false
  }
})

onMounted(() => {
  refreshCount()
  timer = window.setInterval(refreshCount, 25000)
  document.addEventListener('click', onDocClick)
})

onUnmounted(() => {
  if (timer) window.clearInterval(timer)
  document.removeEventListener('click', onDocClick)
})
</script>

<template>
  <div v-if="auth.isAuthenticated" class="notif-root" ref="rootEl">
    <button
      type="button"
      class="bell"
      :aria-label="t('notifications.title')"
      :aria-expanded="open"
      @click.stop="toggle"
    >
      <svg viewBox="0 0 24 24" width="18" height="18" aria-hidden="true">
        <path fill="currentColor" d="M12 22a2.5 2.5 0 0 0 2.45-2h-4.9A2.5 2.5 0 0 0 12 22Zm7-6V11a7 7 0 1 0-14 0v5l-2 2v1h18v-1l-2-2Z"/>
      </svg>
      <span v-if="unread > 0" class="badge">{{ badge }}</span>
    </button>

    <div v-if="open" class="panel" role="dialog" :aria-label="t('notifications.title')" @click.stop>
      <header class="head">
        <strong>{{ t('notifications.title') }}</strong>
        <button type="button" class="link" :disabled="unread === 0" @click="markAll">
          {{ t('notifications.markAll') }}
        </button>
      </header>
      <p v-if="error" class="err">{{ error }}</p>
      <p v-if="loading" class="muted">{{ t('notifications.loading') }}</p>
      <ul v-else-if="items.length" class="list">
        <li v-for="n in items" :key="n.id" :class="{ unread: !n.isRead }">
          <button type="button" class="row" @click="markOne(n)">
            <span class="kind">{{ kindLabel(n.kind) }}</span>
            <strong>{{ n.title }}</strong>
            <span class="body">{{ n.body }}</span>
            <time>{{ formatTime(n.createdAt) }}</time>
          </button>
        </li>
      </ul>
      <p v-else class="muted empty">{{ t('notifications.empty') }}</p>
    </div>
  </div>
</template>

<style scoped>
.notif-root { position: relative; }
.bell {
  position: relative;
  width: 2.35rem;
  height: 2.35rem;
  border-radius: 11px;
  border: 1px solid rgba(95,158,148,.18);
  background: rgba(255,255,255,.72);
  color: var(--wsp-ink);
  display: grid;
  place-items: center;
  cursor: pointer;
}
.bell:hover { background: #fff; }
.badge {
  position: absolute;
  top: -.2rem;
  right: -.25rem;
  min-width: 1.15rem;
  height: 1.15rem;
  padding: 0 .28rem;
  border-radius: 999px;
  background: #b84d5c;
  color: #fff;
  font-size: .68rem;
  font-weight: 700;
  display: grid;
  place-items: center;
  line-height: 1;
}
.panel {
  position: absolute;
  right: 0;
  top: calc(100% + .45rem);
  width: min(22rem, calc(100vw - 1.5rem));
  max-height: min(26rem, 70vh);
  overflow: auto;
  background: rgba(255,252,250,.97);
  border: 1px solid rgba(95,158,148,.16);
  border-radius: 14px;
  box-shadow: var(--wsp-shadow);
  padding: .65rem .55rem .55rem;
  z-index: 40;
}
.head {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: .5rem;
  padding: .2rem .35rem .55rem;
  border-bottom: 1px solid rgba(95,158,148,.12);
}
.head strong { font-size: .95rem; }
.link {
  border: 0;
  background: none;
  color: var(--wsp-accent, #3f7f76);
  font: inherit;
  font-size: .82rem;
  font-weight: 600;
  cursor: pointer;
  padding: .2rem .35rem;
}
.link:disabled { opacity: .4; cursor: not-allowed; }
.list { list-style: none; margin: 0; padding: .35rem 0 0; display: grid; gap: .3rem; }
.row {
  width: 100%;
  text-align: left;
  border: 0;
  background: transparent;
  border-radius: 10px;
  padding: .55rem .55rem;
  display: grid;
  gap: .15rem;
  cursor: pointer;
  font: inherit;
  color: inherit;
}
.row:hover { background: rgba(95,158,148,.08); }
.unread .row { background: rgba(168,216,208,.18); }
.kind {
  font-size: .72rem;
  font-weight: 700;
  letter-spacing: .03em;
  text-transform: uppercase;
  color: var(--wsp-muted);
}
.row strong { font-size: .9rem; }
.body {
  color: var(--wsp-muted);
  font-size: .84rem;
  line-height: 1.35;
  display: -webkit-box;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
  overflow: hidden;
}
time { font-size: .74rem; color: var(--wsp-muted); opacity: .85; }
.muted, .empty { margin: .7rem .4rem; color: var(--wsp-muted); font-size: .88rem; }
.err { margin: .45rem .35rem; color: var(--wsp-danger); font-size: .85rem; }
</style>
