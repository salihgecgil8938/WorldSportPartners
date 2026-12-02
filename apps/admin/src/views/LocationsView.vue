<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'
import Pager from '../components/Pager.vue'
import SearchableSelect from '../components/SearchableSelect.vue'

const { t } = useI18n()
const countries = ref<any[]>([])
const rows = ref<any[]>([])
const parentId = ref('')
const code = ref('')
const nameEn = ref('')
const nameTr = ref('')
const level = ref(1)
const q = ref('')
const page = ref(1)
const pageSize = ref(50)
const total = ref(0)
const totalPages = ref(0)
const loading = ref(false)
const error = ref('')
let searchTimer: number | undefined

async function loadCountries() {
  countries.value = await api('/api/locations?level=0')
}

async function load() {
  loading.value = true
  error.value = ''
  try {
    const params = new URLSearchParams({
      page: String(page.value),
      pageSize: String(pageSize.value),
    })
    if (parentId.value) params.set('parentId', parentId.value)
    else params.set('level', '0')
    if (q.value.trim()) params.set('q', q.value.trim())
    const data = await api<any>(`/api/admin/locations?${params}`)
    rows.value = data.items || []
    total.value = data.total || 0
    totalPages.value = data.totalPages || 0
    page.value = data.page || page.value
    if (data.pageSize) pageSize.value = data.pageSize
  } catch (e: any) {
    error.value = e.message
  } finally {
    loading.value = false
  }
}

onMounted(async () => {
  await loadCountries()
  await load()
})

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

watch(parentId, () => {
  page.value = 1
  level.value = parentId.value ? 1 : 1
  load()
})

async function add() {
  await api('/api/locations', {
    method: 'POST',
    body: JSON.stringify({
      parentId: parentId.value || null,
      code: code.value,
      nameEn: nameEn.value,
      nameTr: nameTr.value,
      level: level.value,
    }),
  })
  code.value = ''
  nameEn.value = ''
  nameTr.value = ''
  await loadCountries()
  await load()
}

const parentOptions = computed(() => [
  { label: `— ${t('locations.countries')} —`, value: '' },
  ...countries.value.map((c) => ({ label: `${c.nameEn} / ${c.nameTr}`, value: c.id })),
])
</script>

<template>
  <div>
    <header class="adm-page-head">
      <h1>{{ t('locations.title') }}</h1>
      <p class="adm-muted">{{ t('locations.sub') }}</p>
    </header>
    <div class="adm-panel adm-stack">
      <div class="toolbar">
        <label class="field">{{ t('locations.parent') }}
          <SearchableSelect v-model="parentId" :options="parentOptions" show-clear />
        </label>
        <input
          v-model="q"
          class="adm-input search"
          type="search"
          :placeholder="t('locations.search')"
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
      <table class="adm-table">
        <thead>
          <tr>
            <th>{{ t('locations.code') }}</th>
            <th>{{ t('locations.nameEn') }}</th>
            <th>{{ t('locations.nameTr') }}</th>
            <th>{{ t('locations.level') }}</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="c in rows" :key="c.id">
            <td><code>{{ c.code }}</code></td>
            <td>{{ c.nameEn }}</td>
            <td>{{ c.nameTr }}</td>
            <td><span class="adm-chip">L{{ c.level }}</span></td>
          </tr>
          <tr v-if="!rows.length && !loading">
            <td colspan="4" class="adm-muted">{{ t('common.empty') }}</td>
          </tr>
        </tbody>
      </table>
      <form class="adm-row" @submit.prevent="add">
        <input v-model="code" class="adm-input" :placeholder="t('locations.code')" required />
        <input v-model="nameEn" class="adm-input" :placeholder="t('locations.nameEn')" required />
        <input v-model="nameTr" class="adm-input" :placeholder="t('locations.nameTr')" required />
        <input v-model.number="level" class="adm-input level" type="number" min="0" max="1" />
        <button class="adm-btn" type="submit">{{ t('locations.add') }}</button>
      </form>
    </div>
  </div>
</template>

<style scoped>
.toolbar {
  display: flex;
  gap: .75rem;
  flex-wrap: wrap;
  align-items: flex-end;
  justify-content: space-between;
}
.field { display: grid; gap: .35rem; min-width: 220px; color: var(--adm-muted); font-size: .9rem; font-weight: 500; }
.search { flex: 1 1 200px; max-width: 320px; }
code {
  font-family: ui-monospace, SFMono-Regular, Menlo, monospace;
  font-size: .82rem;
  background: rgba(215,235,243,.55);
  padding: .12rem .4rem;
  border-radius: 6px;
}
.level { width: 4.5rem; }
.err { color: #b84d5c; margin: 0; }
</style>
