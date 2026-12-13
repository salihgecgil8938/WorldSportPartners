<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'
import Pager from '../components/Pager.vue'

const { t } = useI18n()
const sports = ref<any[]>([])
const code = ref('')
const name = ref('')
const q = ref('')
const page = ref(1)
const pageSize = ref(50)
const total = ref(0)
const totalPages = ref(0)
const loading = ref(false)
const error = ref('')
let searchTimer: number | undefined

function mapSportError(e: any) {
  const code = String(e?.body?.code || '')
  if (code === 'sport_protected' || String(e?.message || '').includes('cannot be deleted'))
    return t(String(e?.message || '').includes('deactivated') ? 'sports.protectedDeactivate' : 'sports.protectedDelete')
  if (code === 'sport_in_use' || String(e?.message || '').includes('in use')) {
    return t('sports.inUse', {
      profiles: e?.body?.profileCount ?? 0,
      requests: e?.body?.requestCount ?? 0,
    })
  }
  if (String(e?.message || '').includes('cannot be deactivated')) return t('sports.protectedDeactivate')
  return String(e?.message || '')
}

async function load() {
  loading.value = true
  error.value = ''
  try {
    const params = new URLSearchParams({
      page: String(page.value),
      pageSize: String(pageSize.value),
    })
    if (q.value.trim()) params.set('q', q.value.trim())
    const data = await api<any>(`/api/admin/sports?${params}`)
    sports.value = data.items || []
    total.value = data.total || 0
    totalPages.value = data.totalPages || 0
    page.value = data.page || page.value
    if (data.pageSize) pageSize.value = data.pageSize
  } catch (e: any) {
    error.value = mapSportError(e)
  } finally {
    loading.value = false
  }
}

onMounted(load)

watch(q, () => {
  window.clearTimeout(searchTimer)
  searchTimer = window.setTimeout(() => {
    page.value = 1
    load()
  }, 280)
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

async function add() {
  error.value = ''
  try {
    await api('/api/sports', { method: 'POST', body: JSON.stringify({ code: code.value, name: name.value }) })
    code.value = ''
    name.value = ''
    page.value = 1
    await load()
  } catch (e: any) {
    error.value = mapSportError(e)
  }
}

async function toggle(s: any) {
  if (s.isProtected) return
  error.value = ''
  try {
    await api(`/api/admin/sports/${s.id}/active`, {
      method: 'POST',
      body: JSON.stringify({ isActive: !s.isActive }),
    })
    await load()
  } catch (e: any) {
    error.value = mapSportError(e)
  }
}

async function hardDelete(s: any) {
  if (s.isProtected || !s.canDelete) return
  if (!confirm(t('sports.confirmDelete'))) return
  error.value = ''
  try {
    await api(`/api/admin/sports/${s.id}`, { method: 'DELETE' })
    await load()
  } catch (e: any) {
    error.value = mapSportError(e)
  }
}

function inUseTitle(s: any) {
  return t('sports.inUse', {
    profiles: s.profileCount ?? 0,
    requests: s.requestCount ?? 0,
  })
}
</script>

<template>
  <div class="wrap">
    <header class="adm-page-head">
      <h1>{{ t('sports.title') }}</h1>
      <p class="adm-muted">{{ t('sports.sub') }}</p>
    </header>
    <div class="adm-panel adm-stack">
      <div class="toolbar">
        <input
          v-model="q"
          class="adm-input search"
          type="search"
          :placeholder="t('sports.search')"
          autocomplete="off"
        />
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
      <p v-if="loading" class="adm-muted">…</p>
      <table class="adm-table">
        <thead>
          <tr>
            <th>{{ t('sports.code') }}</th>
            <th>{{ t('sports.name') }}</th>
            <th>{{ t('sports.active') }}</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="s in sports" :key="s.id">
            <td><code>{{ s.code }}</code></td>
            <td>{{ s.name }}</td>
            <td>
              <span class="adm-chip" :class="{ off: !s.isActive }">{{ s.isActive ? 'ON' : 'OFF' }}</span>
            </td>
            <td class="actions">
              <button
                class="adm-btn ghost"
                type="button"
                :disabled="s.isProtected"
                :title="s.isProtected ? t('sports.protectedDeactivate') : undefined"
                @click="toggle(s)"
              >{{ t('sports.toggle') }}</button>
              <button
                v-if="!s.isProtected"
                class="adm-btn ghost danger"
                type="button"
                :disabled="!s.canDelete"
                :title="s.canDelete ? undefined : inUseTitle(s)"
                @click="hardDelete(s)"
              >{{ t('sports.delete') }}</button>
            </td>
          </tr>
          <tr v-if="!sports.length && !loading">
            <td colspan="4" class="adm-muted">{{ t('common.empty') }}</td>
          </tr>
        </tbody>
      </table>
      <form class="adm-row" @submit.prevent="add">
        <input v-model="code" class="adm-input" :placeholder="t('sports.code')" required />
        <input v-model="name" class="adm-input grow" :placeholder="t('sports.name')" required />
        <button class="adm-btn" type="submit">{{ t('sports.add') }}</button>
      </form>
    </div>
  </div>
</template>

<style scoped>
.toolbar { display: flex; gap: .75rem; flex-wrap: wrap; align-items: center; justify-content: space-between; }
.search { flex: 1 1 220px; max-width: 360px; }
code {
  font-family: ui-monospace, SFMono-Regular, Menlo, monospace;
  font-size: .86rem;
  background: rgba(215,235,243,.55);
  padding: .15rem .4rem;
  border-radius: 6px;
}
.grow { flex: 1 1 180px; }
.err { color: #b84d5c; margin: 0; }
.actions { display: flex; flex-wrap: wrap; gap: .35rem; }
.danger { color: #b84d5c !important; }
.adm-btn:disabled {
  opacity: .45;
  cursor: not-allowed;
  transform: none;
  filter: none;
}
</style>
