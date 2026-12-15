<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'
import { useAuthStore } from '../stores/auth'
import { TABLE_TENNIS_SPORT_ID } from '../constants/sports'
import SearchableSelect from './SearchableSelect.vue'

const OPEN_EVENT = 'wsp-open-urgent-widget'

const { t, locale } = useI18n()
const auth = useAuthStore()

const open = ref(false)
const rootEl = ref<HTMLElement | null>(null)
const activeCount = ref(0)
const items = ref<any[]>([])
const loading = ref(false)
const error = ref('')
const note = ref('')
const countries = ref<any[]>([])
const cities = ref<any[]>([])
const countryId = ref('')
const cityId = ref('')
const playAtLocal = ref('')
const saving = ref(false)
const requestingId = ref('')
const applyingDefaults = ref(false)
let pollTimer: number | undefined

const locName = (l: any) => {
  if (!l) return ''
  return locale.value === 'tr' ? (l.nameTr || l.nameEn) : (l.nameEn || l.nameTr)
}

function pad(n: number) {
  return String(n).padStart(2, '0')
}

function toLocalInput(d: Date) {
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`
}

function roundToQuarter(d: Date) {
  const next = new Date(d)
  const m = next.getMinutes()
  const add = (15 - (m % 15)) % 15
  next.setMinutes(m + (add === 0 ? 15 : add), 0, 0)
  return next
}

const minPlayAt = computed(() => toLocalInput(new Date(Date.now() + 15 * 60 * 1000)))
const maxPlayAt = computed(() => toLocalInput(new Date(Date.now() + 24 * 60 * 60 * 1000)))

function defaultPlayAt() {
  playAtLocal.value = toLocalInput(roundToQuarter(new Date(Date.now() + 60 * 60 * 1000)))
}

function formatPlayAt(iso: string) {
  try {
    return new Date(iso).toLocaleString(locale.value === 'tr' ? 'tr-TR' : 'en-GB', {
      weekday: 'short',
      day: 'numeric',
      month: 'short',
      hour: '2-digit',
      minute: '2-digit',
    })
  } catch {
    return iso
  }
}

function mapErr(raw: string) {
  const s = raw.toLowerCase()
  if (
    s.includes('401') ||
    s.includes('403') ||
    s.includes('unauthorized') ||
    s.includes('session expired') ||
    s.includes('oturum') ||
    s.includes('yeniden giriş') ||
    s.includes('sign in again')
  ) {
    return t('urgent.sessionExpired')
  }
  if (s.includes('already')) return t('urgent.alreadyActive')
  if (s.includes('too many') || s.includes('wait')) return t('urgent.rateLimited')
  if (s.includes('city')) return t('urgent.cityRequired')
  if (s.includes('play time') || s.includes('15') || s.includes('24')) return t('urgent.playAtRequired')
  return raw
}

async function loadTeaser() {
  try {
    const data = await api<{ activeCount: number }>('/api/urgent-posts/teaser')
    activeCount.value = data.activeCount || 0
  } catch {
    /* keep last */
  }
}

async function loadList() {
  if (!auth.isAuthenticated) return
  loading.value = true
  error.value = ''
  try {
    const data = await api<any>('/api/urgent-posts?page=1&pageSize=50')
    items.value = data.items || []
    activeCount.value = typeof data.total === 'number' ? data.total : items.value.length
  } catch (e: any) {
    const msg = mapErr(e.message || '')
    error.value = msg
    if (msg === t('urgent.sessionExpired')) {
      auth.logout()
      items.value = []
    }
  } finally {
    loading.value = false
  }
}

async function loadCountries() {
  if (countries.value.length) return
  try {
    countries.value = await api('/api/locations?level=0')
  } catch {
    countries.value = []
  }
}

async function applyProfileLocation() {
  if (countryId.value) return
  applyingDefaults.value = true
  try {
    const me = await api<any>('/api/profiles/me')
    const loc = me.location
    if (!loc) return
    if (!loc.parentId) {
      countryId.value = loc.id
      cities.value = await api(`/api/locations?parentId=${loc.id}`)
    } else {
      countryId.value = loc.parentId
      cities.value = await api(`/api/locations?parentId=${loc.parentId}`)
      cityId.value = loc.id
    }
  } catch {
    /* optional */
  } finally {
    applyingDefaults.value = false
  }
}

const countryOptions = computed(() =>
  countries.value.map((c) => ({ label: locName(c), value: c.id })),
)
const cityOptions = computed(() =>
  cities.value.map((c) => ({ label: locName(c), value: c.id })),
)

watch(countryId, async (id) => {
  if (applyingDefaults.value) return
  cityId.value = ''
  cities.value = id ? await api(`/api/locations?parentId=${id}`) : []
})

function expand() {
  open.value = true
  error.value = ''
  note.value = ''
  defaultPlayAt()
  loadTeaser()
  if (auth.isAuthenticated) {
    loadList()
    loadCountries().then(applyProfileLocation)
  }
}

function collapse() {
  open.value = false
}

function toggle() {
  if (open.value) collapse()
  else expand()
}

function onOpenEvent() {
  expand()
}

function onDocPointer(ev: PointerEvent) {
  if (!open.value || !rootEl.value) return
  const target = ev.target as HTMLElement | null
  if (target && rootEl.value.contains(target)) return
  if (target?.closest?.('.p-select-overlay, .p-connected-overlay, [data-pc-section="overlay"], [role="listbox"]')) return
  collapse()
}

function onKey(ev: KeyboardEvent) {
  if (ev.key === 'Escape' && open.value) collapse()
}

async function share() {
  error.value = ''
  note.value = ''
  if (!cityId.value) {
    error.value = t('urgent.cityRequired')
    return
  }
  if (!playAtLocal.value) {
    error.value = t('urgent.playAtRequired')
    return
  }
  const playAt = new Date(playAtLocal.value)
  if (Number.isNaN(playAt.getTime())) {
    error.value = t('urgent.playAtRequired')
    return
  }
  saving.value = true
  try {
    await api('/api/urgent-posts', {
      method: 'POST',
      body: JSON.stringify({
        cityLocationId: cityId.value,
        playAt: playAt.toISOString(),
      }),
    })
    await loadList()
  } catch (e: any) {
    const msg = mapErr(e.message || '')
    error.value = msg
    if (msg === t('urgent.sessionExpired')) {
      auth.logout()
      items.value = []
    }
  } finally {
    saving.value = false
  }
}

async function remove(id: string) {
  error.value = ''
  try {
    await api(`/api/urgent-posts/${id}`, { method: 'DELETE' })
    items.value = items.value.filter((x) => x.id !== id)
    await loadTeaser()
  } catch (e: any) {
    error.value = mapErr(e.message || '')
  }
}

async function requestPartner(row: any) {
  error.value = ''
  note.value = ''
  requestingId.value = row.id
  try {
    await api('/api/partners/requests', {
      method: 'POST',
      body: JSON.stringify({
        toUserProfileId: row.userProfileId,
        sportId: TABLE_TENNIS_SPORT_ID,
        intent: 'Partner',
        message: t('urgent.requestMessage'),
      }),
    })
    note.value = t('urgent.requestSent')
    row.requestSent = true
  } catch (e: any) {
    error.value = e.message
  } finally {
    requestingId.value = ''
  }
}

watch(
  () => auth.isAuthenticated,
  (ok) => {
    if (!ok) items.value = []
    else if (open.value) {
      loadList()
      loadCountries().then(applyProfileLocation)
    }
  },
)

onMounted(() => {
  defaultPlayAt()
  loadTeaser()
  window.addEventListener(OPEN_EVENT, onOpenEvent)
  document.addEventListener('pointerdown', onDocPointer)
  document.addEventListener('keydown', onKey)
  pollTimer = window.setInterval(() => {
    loadTeaser()
    if (open.value && auth.isAuthenticated) loadList()
  }, 20000)
})

onBeforeUnmount(() => {
  window.removeEventListener(OPEN_EVENT, onOpenEvent)
  document.removeEventListener('pointerdown', onDocPointer)
  document.removeEventListener('keydown', onKey)
  if (pollTimer) window.clearInterval(pollTimer)
})
</script>

<template>
  <div ref="rootEl" class="urgent-root">
    <div v-if="open" class="panel" role="dialog" :aria-label="t('urgent.title')">
      <header class="head">
        <div>
          <p class="kicker">{{ t('urgent.kicker') }}</p>
          <strong>{{ t('urgent.title') }}</strong>
        </div>
        <button type="button" class="icon-btn" :aria-label="t('urgent.close')" @click="collapse">×</button>
      </header>

      <p class="lead">{{ t('urgent.lead') }}</p>
      <p class="count">{{ t('urgent.lookingCount', { n: activeCount }) }}</p>

      <template v-if="!auth.isAuthenticated">
        <p class="lock">{{ t('urgent.lockLead') }}</p>
        <div class="actions">
          <router-link class="wsp-btn" to="/register" @click="collapse">{{ t('urgent.join') }}</router-link>
          <router-link class="wsp-btn ghost" to="/login" @click="collapse">{{ t('nav.login') }}</router-link>
        </div>
      </template>

      <template v-else>
        <form class="form" @submit.prevent="share">
          <label class="wsp-label">{{ t('urgent.country') }}
            <SearchableSelect v-model="countryId" :options="countryOptions" />
          </label>
          <label class="wsp-label">{{ t('urgent.city') }}
            <SearchableSelect v-model="cityId" :options="cityOptions" />
          </label>
          <label class="wsp-label">{{ t('urgent.playAt') }}
            <input
              v-model="playAtLocal"
              class="wsp-input"
              type="datetime-local"
              :min="minPlayAt"
              :max="maxPlayAt"
              required
            />
          </label>
          <p class="hint">{{ t('urgent.expiresHint') }}</p>
          <button class="wsp-btn" type="submit" :disabled="saving">{{ t('urgent.share') }}</button>
        </form>

        <p v-if="error" class="err">{{ error }}</p>
        <p v-else-if="note" class="ok">{{ note }}</p>

        <ul v-if="items.length" class="list">
          <li v-for="row in items" :key="row.id">
            <div class="who">
              <strong>{{ row.displayName }}</strong>
              <span>{{ [locName(row.country), locName(row.city), formatPlayAt(row.playAt)].filter(Boolean).join(' · ') }}</span>
            </div>
            <button
              v-if="row.isMine"
              type="button"
              class="link danger"
              @click="remove(row.id)"
            >{{ t('urgent.remove') }}</button>
            <button
              v-else-if="!row.requestSent"
              type="button"
              class="link"
              :disabled="requestingId === row.id"
              @click="requestPartner(row)"
            >{{ t('urgent.requestCta') }}</button>
            <span v-else class="ok tiny">{{ t('urgent.requestSent') }}</span>
          </li>
        </ul>
        <p v-else-if="!loading" class="empty">{{ t('urgent.empty') }}</p>
      </template>
    </div>

    <button
      type="button"
      class="fab"
      :class="{ on: open }"
      :aria-expanded="open"
      :aria-label="t('urgent.openWidget')"
      @click="toggle"
    >
      <span class="pulse" aria-hidden="true" />
      <svg viewBox="0 0 24 24" width="26" height="26" fill="none" aria-hidden="true">
        <path d="M5 6.5A3.5 3.5 0 0 1 8.5 3h7A3.5 3.5 0 0 1 19 6.5v6A3.5 3.5 0 0 1 15.5 16H12l-4.2 3.2c-.7.54-1.8.04-1.8-.86V16H8.5A3.5 3.5 0 0 1 5 12.5v-6Z" stroke="currentColor" stroke-width="1.7" />
        <circle cx="9" cy="9.5" r="1" fill="currentColor" />
        <circle cx="12" cy="9.5" r="1" fill="currentColor" />
        <circle cx="15" cy="9.5" r="1" fill="currentColor" />
      </svg>
    </button>
  </div>
</template>

<style scoped>
.urgent-root {
  position: fixed;
  right: 1.1rem;
  bottom: calc(1.1rem + env(safe-area-inset-bottom, 0px));
  z-index: 45;
  display: flex;
  flex-direction: column;
  align-items: flex-end;
  gap: .7rem;
  pointer-events: none;
}
.panel, .fab { pointer-events: auto; }
.panel {
  width: min(22.5rem, calc(100vw - 1.6rem));
  max-height: min(28rem, 70vh);
  overflow: auto;
  padding: .85rem .85rem .95rem;
  background: rgba(255, 252, 250, .97);
  border: 1px solid rgba(95, 158, 148, .2);
  border-radius: 16px;
  box-shadow: 0 18px 44px rgba(22, 40, 36, .18);
}
.head {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  gap: .5rem;
}
.kicker {
  margin: 0 0 .15rem;
  font-size: .7rem;
  font-weight: 700;
  letter-spacing: .1em;
  text-transform: uppercase;
  color: var(--wsp-accent-strong);
}
.head strong {
  font-family: var(--font-display);
  font-size: 1.08rem;
}
.icon-btn {
  border: 0;
  background: transparent;
  font-size: 1.4rem;
  line-height: 1;
  cursor: pointer;
  color: var(--wsp-muted);
  padding: .1rem .35rem;
}
.lead, .lock, .count, .hint, .empty {
  margin: .45rem 0 0;
  color: var(--wsp-muted);
  font-size: .88rem;
}
.count { font-weight: 650; color: var(--wsp-accent-ink); }
.actions {
  display: flex;
  flex-wrap: wrap;
  gap: .5rem;
  margin-top: .75rem;
}
.form {
  display: grid;
  gap: .55rem;
  margin-top: .7rem;
}
.wsp-label { display: grid; gap: .25rem; font-size: .82rem; font-weight: 600; }
.wsp-input {
  width: 100%;
  border: 1px solid rgba(95, 158, 148, .22);
  border-radius: 10px;
  padding: .5rem .65rem;
  font: inherit;
}
.hint { margin: 0; font-size: .75rem; }
.err { color: var(--wsp-danger); font-size: .85rem; margin: .45rem 0 0; }
.ok { color: var(--wsp-ok); font-size: .85rem; margin: .45rem 0 0; }
.ok.tiny { font-size: .78rem; margin: 0; }
.list {
  list-style: none;
  margin: .75rem 0 0;
  padding: 0;
  display: grid;
  gap: .45rem;
}
.list li {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  gap: .5rem;
  padding: .5rem .55rem;
  border-radius: 10px;
  background: rgba(215, 239, 232, .35);
}
.who { display: grid; gap: .12rem; min-width: 0; }
.who strong { font-size: .9rem; }
.who span { font-size: .78rem; color: var(--wsp-muted); }
.link {
  border: 0;
  background: none;
  color: var(--wsp-accent-strong);
  font: inherit;
  font-size: .78rem;
  font-weight: 650;
  cursor: pointer;
  white-space: nowrap;
  padding: .1rem 0;
}
.link.danger { color: var(--wsp-danger); }
.fab {
  position: relative;
  width: 3.5rem;
  height: 3.5rem;
  border: 0;
  border-radius: 50%;
  cursor: pointer;
  color: #fff;
  background: linear-gradient(160deg, #5fa094, #3f7f76);
  box-shadow: 0 10px 24px rgba(63, 127, 118, .35);
  display: grid;
  place-items: center;
}
.fab.on { filter: brightness(1.05); }
.pulse {
  position: absolute;
  inset: -3px;
  border-radius: 50%;
  border: 2px solid rgba(95, 158, 148, .7);
  animation: blink 1.6s ease-in-out infinite;
}
@keyframes blink {
  0%, 100% { opacity: .25; transform: scale(1); }
  50% { opacity: 1; transform: scale(1.08); }
}
@media (prefers-reduced-motion: reduce) {
  .pulse { animation: none; opacity: .7; }
}
</style>
