<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'
import Pager from '../components/Pager.vue'

const { t, locale } = useI18n()
const items = ref<any[]>([])
const selected = ref<string[]>([])
const status = ref('unread')
const kind = ref('')
const page = ref(1)
const pageSize = ref(20)
const total = ref(0)
const totalPages = ref(0)
const unread = ref(0)
const loading = ref(false)
const error = ref('')
const detail = ref<any | null>(null)

async function load() {
  loading.value = true
  error.value = ''
  try {
    const params = new URLSearchParams({
      page: String(page.value),
      pageSize: String(pageSize.value),
    })
    if (status.value) params.set('status', status.value)
    if (kind.value) params.set('kind', kind.value)
    const data = await api<any>(`/api/admin/contact?${params}`)
    items.value = data.items || []
    total.value = data.total || 0
    totalPages.value = data.totalPages || 0
    unread.value = data.unread || 0
    page.value = data.page || page.value
    selected.value = selected.value.filter((id) => items.value.some((x) => x.id === id))
  } catch (e: any) {
    error.value = e.message
  } finally {
    loading.value = false
  }
}

onMounted(load)
watch([status, kind], () => {
  page.value = 1
  load()
})

function setPage(p: number) {
  if (p === page.value) return
  page.value = p
  load()
}

function setPageSize(size: number) {
  if (size === pageSize.value) return
  pageSize.value = size
  page.value = 1
  load()
}

function toggleAll(ev: Event) {
  const checked = (ev.target as HTMLInputElement).checked
  selected.value = checked ? items.value.map((x) => x.id) : []
}

function toggleOne(id: string, ev: Event) {
  const checked = (ev.target as HTMLInputElement).checked
  if (checked) selected.value = [...new Set([...selected.value, id])]
  else selected.value = selected.value.filter((x) => x !== id)
}

function applyLocalRead(ids: string[]) {
  const idSet = new Set(ids)
  let newlyRead = 0
  for (const row of items.value) {
    if (!idSet.has(row.id) || row.isRead) continue
    row.isRead = true
    row.readAt = new Date().toISOString()
    newlyRead++
  }
  if (newlyRead > 0) unread.value = Math.max(0, unread.value - newlyRead)
  if (detail.value && idSet.has(detail.value.id) && !detail.value.isRead) {
    detail.value = { ...detail.value, isRead: true, readAt: new Date().toISOString() }
  }
}

async function markSelected() {
  if (!selected.value.length) return
  error.value = ''
  try {
    await api('/api/admin/contact/mark-read', {
      method: 'POST',
      body: JSON.stringify({ ids: selected.value }),
    })
    selected.value = []
    await load()
  } catch (e: any) {
    error.value = e.message
  }
}

async function markAll() {
  if (!confirm(t('contact.confirmMarkAll'))) return
  error.value = ''
  try {
    await api('/api/admin/contact/mark-all-read', { method: 'POST' })
    selected.value = []
    await load()
  } catch (e: any) {
    error.value = e.message
  }
}

async function openDetail(row: any) {
  detail.value = row
  if (row.isRead) return
  error.value = ''
  try {
    await api('/api/admin/contact/mark-read', {
      method: 'POST',
      body: JSON.stringify({ ids: [row.id] }),
    })
    applyLocalRead([row.id])
    // Unread filter: leave row visible while detail is open; refresh on close.
  } catch (e: any) {
    error.value = e.message
  }
}

function closeDetail() {
  const wasUnreadFilter = status.value === 'unread'
  const id = detail.value?.id
  detail.value = null
  if (wasUnreadFilter && id) {
    // Drop just-read rows from the unread list after closing.
    load()
  }
}

function kindLabel(k: string) {
  return t(`contact.kind${k}`)
}

function formatWhen(iso: string) {
  try {
    return new Date(iso).toLocaleString(locale.value === 'tr' ? 'tr-TR' : 'en-GB', {
      dateStyle: 'medium',
      timeStyle: 'short',
    })
  } catch {
    return iso
  }
}
</script>

<template>
  <div>
    <header class="adm-page-head">
      <h1>{{ t('contact.title') }}</h1>
      <p class="adm-muted">{{ t('contact.sub') }} · {{ t('contact.unreadCount', { n: unread }) }}</p>
    </header>
    <div class="adm-panel adm-stack">
      <div class="filters">
        <select v-model="status" class="adm-input filter">
          <option value="">{{ t('contact.filterAll') }}</option>
          <option value="unread">{{ t('contact.filterUnread') }}</option>
          <option value="read">{{ t('contact.filterRead') }}</option>
        </select>
        <select v-model="kind" class="adm-input filter">
          <option value="">{{ t('contact.filterKindAll') }}</option>
          <option value="Advertising">{{ t('contact.kindAdvertising') }}</option>
          <option value="Request">{{ t('contact.kindRequest') }}</option>
          <option value="Partnership">{{ t('contact.kindPartnership') }}</option>
          <option value="Coach">{{ t('contact.kindCoach') }}</option>
          <option value="Other">{{ t('contact.kindOther') }}</option>
        </select>
        <button class="adm-btn" type="button" :disabled="!selected.length" @click="markSelected">
          {{ t('contact.markSelected') }}
        </button>
        <button class="adm-btn ghost" type="button" @click="markAll">{{ t('contact.markAll') }}</button>
      </div>
      <div class="toolbar">
        <Pager
          :page="page"
          :page-size="pageSize"
          :total-pages="totalPages"
          :total="total"
          @update:page="setPage"
          @update:page-size="setPageSize"
        />
      </div>
      <p v-if="error" class="err">{{ error }}</p>
      <table class="adm-table">
        <thead>
          <tr>
            <th><input type="checkbox" @change="toggleAll" /></th>
            <th>{{ t('contact.when') }}</th>
            <th>{{ t('contact.kind') }}</th>
            <th>{{ t('contact.fullName') }}</th>
            <th>{{ t('contact.subject') }}</th>
            <th>{{ t('contact.status') }}</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="row in items" :key="row.id" :class="{ unread: !row.isRead }">
            <td>
              <input
                type="checkbox"
                :checked="selected.includes(row.id)"
                @change="toggleOne(row.id, $event)"
              />
            </td>
            <td class="adm-muted">{{ formatWhen(row.createdAt) }}</td>
            <td><span class="adm-chip">{{ kindLabel(row.kind) }}</span></td>
            <td>
              <strong>{{ row.fullName }}</strong>
              <div class="adm-muted small">{{ row.email }}</div>
            </td>
            <td>{{ row.subject }}</td>
            <td>
              <span class="adm-chip" :class="{ off: row.isRead }">
                {{ row.isRead ? t('contact.read') : t('contact.unread') }}
              </span>
            </td>
            <td>
              <button class="adm-btn ghost" type="button" @click="openDetail(row)">{{ t('contact.view') }}</button>
            </td>
          </tr>
          <tr v-if="!items.length && !loading">
            <td colspan="7" class="adm-muted">{{ t('common.empty') }}</td>
          </tr>
        </tbody>
      </table>
    </div>

    <div v-if="detail" class="modal-backdrop" @click.self="closeDetail">
      <div class="modal" role="dialog" aria-modal="true">
        <header class="modal-head">
          <h2>{{ detail.subject }}</h2>
          <button class="adm-btn ghost" type="button" @click="closeDetail">×</button>
        </header>
        <p class="adm-muted">
          {{ kindLabel(detail.kind) }} · {{ formatWhen(detail.createdAt) }}
          · {{ detail.isRead ? t('contact.read') : t('contact.unread') }}
        </p>
        <p><strong>{{ detail.fullName }}</strong> · {{ detail.email }}</p>
        <p v-if="detail.phone" class="adm-muted">{{ detail.phone }}</p>
        <p class="body">{{ detail.message }}</p>
      </div>
    </div>
  </div>
</template>

<style scoped>
.filters { display: flex; flex-wrap: wrap; gap: .65rem; align-items: center; }
.filter { min-width: 140px; }
.toolbar { display: flex; justify-content: flex-end; }
.err { color: #b84d5c; margin: 0; }
.unread { background: rgba(215, 239, 232, .35); }
.small { font-size: .82rem; }
.modal-backdrop {
  position: fixed; inset: 0; background: rgba(20,24,32,.45);
  display: grid; place-items: center; z-index: 40; padding: 1rem;
}
.modal {
  background: #fff; border-radius: 12px; width: min(640px, 100%);
  max-height: 90vh; overflow: auto; padding: 1.1rem 1.25rem 1.35rem;
  box-shadow: 0 16px 48px rgba(0,0,0,.18);
}
.modal-head { display: flex; justify-content: space-between; align-items: center; gap: .5rem; }
.modal-head h2 { margin: 0; font-size: 1.1rem; }
.body { white-space: pre-wrap; line-height: 1.55; }
</style>
