<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'
import Pager from '../components/Pager.vue'

const { t } = useI18n()
const items = ref<any[]>([])
const page = ref(1)
const pageSize = ref(25)
const total = ref(0)
const totalPages = ref(0)
const error = ref('')

async function load() {
  error.value = ''
  try {
    const params = new URLSearchParams({
      page: String(page.value),
      pageSize: String(pageSize.value),
      direction: 'incoming',
    })
    const data = await api<any>(`/api/partners/requests?${params}`)
    items.value = data.items || []
    total.value = data.total || 0
    totalPages.value = data.totalPages || 0
    if (data.page) page.value = data.page
    if (data.pageSize) pageSize.value = data.pageSize
  } catch (e: any) {
    error.value = e.message
  }
}

onMounted(load)

function onPage(p: number) {
  page.value = p
  load()
}

function onPageSize(size: number) {
  if (size === pageSize.value) return
  pageSize.value = size
  page.value = 1
  load()
}

async function respond(id: string, accept: boolean) {
  error.value = ''
  try {
    await api(`/api/partners/requests/${id}/respond`, {
      method: 'POST',
      body: JSON.stringify({ accept }),
    })
    await load()
  } catch (e: any) {
    error.value = e.message
  }
}

function statusKey(status: string | number) {
  const s = String(status)
  if (s === '0' || s === 'Pending') return 'pending'
  if (s === '1' || s === 'Accepted') return 'accepted'
  if (s === '2' || s === 'Rejected') return 'rejected'
  if (s === '3' || s === 'Cancelled') return 'cancelled'
  return 'pending'
}

function intentLabel(intent: string) {
  const key = String(intent || '').toLowerCase()
  if (key === 'lesson') return t('requests.intentLesson')
  if (key === 'contact') return t('requests.intentContact')
  return t('requests.intentPartner')
}
</script>

<template>
  <div class="page wsp-stack wsp-rise">
    <header class="wsp-page-head">
      <h1>{{ t('requests.title') }}</h1>
      <p>{{ t('requests.sub') }}</p>
    </header>
    <p v-if="error" class="wsp-err">{{ error }}</p>
    <Pager
      v-if="total > 0"
      :page="page"
      :page-size="pageSize"
      :total-pages="totalPages"
      :total="total"
      @update:page="onPage"
      @update:page-size="onPageSize"
    />
    <p v-if="!items.length && !error" class="wsp-empty">{{ t('requests.empty') }}</p>
    <ul class="list">
      <li v-for="r in items" :key="r.id" class="wsp-panel row">
        <div class="meta">
          <div class="top-line">
            <span class="wsp-chip" :class="statusKey(r.status)">{{ r.status }}</span>
            <span v-if="r.intent && r.intent !== 'Partner'" class="wsp-chip intent">{{ intentLabel(r.intent) }}</span>
            <span class="dir">{{ t('requests.incoming') }}</span>
          </div>
          <strong>{{ r.from.displayName }}</strong>
          <p class="wsp-muted">{{ r.sport.name }}</p>
        </div>
        <div v-if="statusKey(r.status) === 'pending'" class="wsp-row">
          <button type="button" class="wsp-btn" @click="respond(r.id, true)">{{ t('requests.accept') }}</button>
          <button type="button" class="wsp-btn danger" @click="respond(r.id, false)">{{ t('requests.reject') }}</button>
        </div>
      </li>
    </ul>
    <Pager
      v-if="total > 0"
      :page="page"
      :page-size="pageSize"
      :total-pages="totalPages"
      :total="total"
      @update:page="onPage"
      @update:page-size="onPageSize"
    />
  </div>
</template>

<style scoped>
.list { list-style: none; padding: 0; margin: 0; display: grid; gap: .85rem; }
.row {
  display: flex;
  justify-content: space-between;
  gap: 1rem;
  flex-wrap: wrap;
  align-items: center;
}
.meta { display: grid; gap: .35rem; }
.top-line { display: flex; gap: .55rem; align-items: center; flex-wrap: wrap; }
.dir { color: var(--wsp-muted); font-size: .88rem; font-weight: 500; }
.intent { background: rgba(95, 158, 148, 0.18); color: #1f3d38; }
.meta p { margin: 0; }
</style>
