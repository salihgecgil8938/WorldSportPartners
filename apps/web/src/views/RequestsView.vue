<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'

const { t } = useI18n()
const items = ref<any[]>([])
const error = ref('')

async function load() {
  try {
    items.value = await api('/api/partners/requests')
  } catch (e: any) {
    error.value = e.message
  }
}

onMounted(load)

async function respond(id: string, accept: boolean) {
  await api(`/api/partners/requests/${id}/respond`, {
    method: 'POST',
    body: JSON.stringify({ accept }),
  })
  await load()
}

async function withdraw(id: string) {
  error.value = ''
  try {
    await api(`/api/partners/requests/${id}/withdraw`, {
      method: 'POST',
      body: '{}',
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
</script>

<template>
  <div class="page wsp-stack wsp-rise">
    <header class="wsp-page-head">
      <h1>{{ t('requests.title') }}</h1>
      <p>{{ t('requests.sub') }}</p>
    </header>
    <p v-if="error" class="wsp-err">{{ error }}</p>
    <p v-if="!items.length && !error" class="wsp-empty">{{ t('requests.sub') }}</p>
    <ul class="list">
      <li v-for="r in items" :key="r.id" class="wsp-panel row">
        <div class="meta">
          <div class="top-line">
            <span class="wsp-chip" :class="statusKey(r.status)">{{ r.status }}</span>
            <span class="dir">{{ r.direction === 'incoming' ? t('requests.incoming') : t('requests.outgoing') }}</span>
          </div>
          <strong>{{ r.from.displayName }} → {{ r.to.displayName }}</strong>
          <p class="wsp-muted">{{ r.sport.name }}</p>
        </div>
        <div v-if="r.direction === 'incoming' && statusKey(r.status) === 'pending'" class="wsp-row">
          <button type="button" class="wsp-btn" @click="respond(r.id, true)">{{ t('requests.accept') }}</button>
          <button type="button" class="wsp-btn danger" @click="respond(r.id, false)">{{ t('requests.reject') }}</button>
        </div>
        <div v-else-if="r.direction === 'outgoing' && statusKey(r.status) === 'pending'" class="wsp-row">
          <button type="button" class="wsp-btn secondary" @click="withdraw(r.id)">{{ t('requests.withdraw') }}</button>
        </div>
      </li>
    </ul>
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
.meta p { margin: 0; }
</style>
