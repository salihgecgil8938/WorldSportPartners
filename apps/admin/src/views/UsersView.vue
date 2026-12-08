<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'
import Pager from '../components/Pager.vue'

const { t } = useI18n()
const users = ref<any[]>([])
const q = ref('')
const page = ref(1)
const pageSize = ref(50)
const total = ref(0)
const totalPages = ref(0)
const loading = ref(false)
const error = ref('')
let searchTimer: number | undefined

async function load() {
  loading.value = true
  error.value = ''
  try {
    const params = new URLSearchParams({
      page: String(page.value),
      pageSize: String(pageSize.value),
    })
    if (q.value.trim()) params.set('q', q.value.trim())
    const data = await api<any>(`/api/admin/users?${params}`)
    users.value = data.items || []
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

async function toggle(u: any) {
  await api(`/api/admin/users/${u.id}/active`, {
    method: 'POST',
    body: JSON.stringify({ isActive: !u.isActive }),
  })
  await load()
}
</script>

<template>
  <div>
    <header class="adm-page-head">
      <h1>{{ t('users.title') }}</h1>
      <p class="adm-muted">{{ t('users.sub') }}</p>
    </header>
    <div class="adm-panel adm-stack">
      <div class="toolbar">
        <input
          v-model="q"
          class="adm-input search"
          type="search"
          :placeholder="t('users.search')"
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
            <th>{{ t('users.name') }}</th>
            <th>{{ t('users.email') }}</th>
            <th>{{ t('users.roles') }}</th>
            <th>{{ t('users.rate') }}</th>
            <th>{{ t('users.active') }}</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="u in users" :key="u.id">
            <td><strong>{{ u.displayName }}</strong></td>
            <td class="adm-muted">{{ u.email }}</td>
            <td>
              <span v-if="u.isCoach" class="adm-chip">{{ t('users.coach') }}</span>
              <span v-if="u.isAthlete" class="adm-chip">{{ t('users.athlete') }}</span>
            </td>
            <td class="adm-muted">
              <template v-if="u.isCoach && u.coachHourlyRate != null">
                {{ u.coachHourlyRate }} {{ u.coachHourlyCurrency }}
              </template>
              <template v-else-if="u.isCoach">—</template>
              <template v-else></template>
            </td>
            <td>
              <span class="adm-chip" :class="{ off: !u.isActive }">{{ u.isActive ? 'ON' : 'OFF' }}</span>
            </td>
            <td>
              <button class="adm-btn ghost" type="button" @click="toggle(u)">{{ t('users.toggle') }}</button>
            </td>
          </tr>
          <tr v-if="!users.length && !loading">
            <td colspan="6" class="adm-muted">{{ t('common.empty') }}</td>
          </tr>
        </tbody>
      </table>
    </div>
  </div>
</template>

<style scoped>
.toolbar { display: flex; gap: .75rem; flex-wrap: wrap; align-items: center; justify-content: space-between; }
.search { flex: 1 1 220px; max-width: 360px; }
.err { color: #b84d5c; margin: 0; }
</style>
