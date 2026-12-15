<script setup lang="ts">
import { onMounted, reactive, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api, identity } from '../api/client'
import Pager from '../components/Pager.vue'
import SearchableSelect from '../components/SearchableSelect.vue'

const { t } = useI18n()
const users = ref<any[]>([])
const q = ref('')
const type = ref('')
const active = ref('')
const locationId = ref('')
const countries = ref<any[]>([])
const page = ref(1)
const pageSize = ref(50)
const total = ref(0)
const totalPages = ref(0)
const loading = ref(false)
const purging = ref(false)
const error = ref('')
const modalOpen = ref(false)
const modalError = ref('')
const modalSaving = ref(false)
const form = reactive({
  id: '',
  identityUserId: '',
  displayName: '',
  email: '',
  aboutText: '',
  preferredVenue: '',
  club: '',
  locationId: '' as string,
  isCoach: false,
  isAthlete: true,
  coachStartYear: null as number | null,
  athleteStartYear: null as number | null,
  coachHourlyRate: null as number | null,
  coachHourlyCurrency: 'EUR',
  isActive: true,
  isAdmin: false,
  emailConfirmed: false,
  newPassword: '',
  confirmPassword: '',
})
let searchTimer: number | undefined

async function loadCountries() {
  try {
    countries.value = await api('/api/locations?level=0')
  } catch {
    countries.value = []
  }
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
    if (type.value) params.set('type', type.value)
    if (active.value) params.set('active', active.value)
    if (locationId.value) params.set('locationId', locationId.value)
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

onMounted(async () => {
  await loadCountries()
  await load()
})

watch([q, type, active, locationId], () => {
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

async function openEdit(u: any) {
  modalError.value = ''
  modalSaving.value = false
  try {
    const detail = await api<any>(`/api/admin/users/${u.id}`)
    form.id = detail.id
    form.identityUserId = detail.identityUserId
    form.displayName = detail.displayName || ''
    form.email = detail.email || ''
    form.aboutText = detail.aboutText || ''
    form.preferredVenue = detail.preferredVenue || ''
    form.club = detail.club || ''
    form.locationId = detail.locationId || ''
    form.isCoach = !!detail.isCoach
    form.isAthlete = !!detail.isAthlete
    form.coachStartYear = detail.coachStartYear ?? null
    form.athleteStartYear = detail.athleteStartYear ?? null
    form.coachHourlyRate = detail.coachHourlyRate ?? null
    form.coachHourlyCurrency = detail.coachHourlyCurrency || 'EUR'
    form.isActive = !!detail.isActive
    form.isAdmin = !!detail.isAdmin
    form.emailConfirmed = false
    form.newPassword = ''
    form.confirmPassword = ''

    if (detail.identityUserId) {
      try {
        const idUser = await identity<any>(`/account/admin/users/${detail.identityUserId}`)
        form.emailConfirmed = !!idUser.emailConfirmed
      } catch {
        // Identity lookup is best-effort for the modal; profile edit still works.
      }
    }

    modalOpen.value = true
  } catch (e: any) {
    error.value = e.message
  }
}

function closeModal() {
  modalOpen.value = false
}

async function saveProfile() {
  modalError.value = ''
  if (!form.isCoach && !form.isAthlete) {
    modalError.value = t('users.needType')
    return
  }
  if (form.aboutText.trim().length < 20) {
    modalError.value = t('users.aboutMin')
    return
  }
  modalSaving.value = true
  try {
    await api(`/api/admin/users/${form.id}`, {
      method: 'PUT',
      body: JSON.stringify({
        displayName: form.displayName,
        aboutText: form.aboutText,
        locationId: form.locationId || null,
        preferredVenue: form.preferredVenue || null,
        club: form.club,
        isCoach: form.isCoach,
        isAthlete: form.isAthlete,
        coachStartYear: form.isCoach ? form.coachStartYear : null,
        athleteStartYear: form.isAthlete ? form.athleteStartYear : null,
        coachHourlyRate: form.isCoach ? form.coachHourlyRate : null,
        coachHourlyCurrency: form.isCoach ? form.coachHourlyCurrency : null,
        isActive: form.isActive,
      }),
    })

    if (form.identityUserId) {
      await identity('/account/admin/set-email-confirmed', {
        method: 'POST',
        body: JSON.stringify({
          userId: form.identityUserId,
          emailConfirmed: form.emailConfirmed,
        }),
      })
    }

    await load()
    closeModal()
  } catch (e: any) {
    modalError.value = e.message
  } finally {
    modalSaving.value = false
  }
}

async function savePassword() {
  modalError.value = ''
  if (form.newPassword.length < 8) {
    modalError.value = t('users.passwordMin')
    return
  }
  if (form.newPassword !== form.confirmPassword) {
    modalError.value = t('users.passwordMismatch')
    return
  }
  modalSaving.value = true
  try {
    await identity('/account/admin/set-password', {
      method: 'POST',
      body: JSON.stringify({
        userId: form.identityUserId,
        newPassword: form.newPassword,
      }),
    })
    form.newPassword = ''
    form.confirmPassword = ''
    modalError.value = ''
    alert(t('users.passwordSaved'))
  } catch (e: any) {
    modalError.value = e.message
  } finally {
    modalSaving.value = false
  }
}

async function toggle(u: any) {
  error.value = ''
  try {
    await api(`/api/admin/users/${u.id}/active`, {
      method: 'POST',
      body: JSON.stringify({ isActive: !u.isActive }),
    })
    await load()
  } catch (e: any) {
    error.value = e.message
  }
}

async function purgeBots() {
  if (!confirm(t('users.confirmPurgeBots'))) return
  error.value = ''
  purging.value = true
  try {
    const res = await api<any>('/api/admin/users/bots', { method: 'DELETE' })
    alert(res?.message || t('users.purgeDone', { n: res?.deleted ?? 0 }))
    await load()
  } catch (e: any) {
    error.value = e.message
  } finally {
    purging.value = false
  }
}

async function hardDelete(u: any) {
  if (!confirm(t('users.confirmDelete'))) return
  error.value = ''
  modalError.value = ''
  try {
    const result = await api<any>(`/api/admin/users/${u.id}`, { method: 'DELETE' })
    const identityUserId = result?.identityUserId || u.identityUserId || form.identityUserId
    if (identityUserId) {
      try {
        await identity(`/account/admin/users/${identityUserId}`, { method: 'DELETE' })
      } catch (e: any) {
        error.value = t('users.identityDeletePartial', { detail: e.message })
      }
    }
    if (modalOpen.value && form.id === u.id) closeModal()
    await load()
  } catch (e: any) {
    error.value = e.message
  }
}

const yearNow = new Date().getFullYear()
</script>

<template>
  <div>
    <header class="adm-page-head">
      <h1>{{ t('users.title') }}</h1>
      <p class="adm-muted">{{ t('users.sub') }}</p>
    </header>
    <div class="adm-panel adm-stack">
      <div class="filters">
        <input
          v-model="q"
          class="adm-input search"
          type="search"
          :placeholder="t('users.search')"
          autocomplete="off"
        />
        <select v-model="type" class="adm-input filter">
          <option value="">{{ t('users.filterTypeAll') }}</option>
          <option value="coach">{{ t('users.coach') }}</option>
          <option value="athlete">{{ t('users.athlete') }}</option>
          <option value="both">{{ t('users.both') }}</option>
          <option value="admin">{{ t('users.admin') }}</option>
          <option value="bot">{{ t('users.bot') }}</option>
        </select>
        <select v-model="active" class="adm-input filter">
          <option value="">{{ t('users.filterActiveAll') }}</option>
          <option value="active">{{ t('users.filterActiveOn') }}</option>
          <option value="inactive">{{ t('users.filterActiveOff') }}</option>
        </select>
        <SearchableSelect
          v-model="locationId"
          class="filter-loc"
          :options="countries.map((c) => ({ value: c.id, label: `${c.nameTr || c.nameEn} (${c.code})` }))"
          :placeholder="t('users.filterCountry')"
          show-clear
        />
      </div>
      <div class="toolbar">
        <button class="adm-btn ghost danger" type="button" :disabled="purging" @click="purgeBots">{{ t('users.purgeBots') }}</button>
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
            <td>
              <strong>{{ u.displayName }}</strong>
            </td>
            <td class="adm-muted">{{ u.email }}</td>
            <td>
              <span v-if="u.isAdmin" class="adm-chip">{{ t('users.admin') }}</span>
              <span v-if="u.isBot" class="adm-chip bot">{{ t('users.bot') }}</span>
              <span v-if="u.isCoach" class="adm-chip">{{ t('users.coach') }}</span>
              <span v-if="u.isAthlete" class="adm-chip">{{ t('users.athlete') }}</span>
            </td>
            <td class="adm-muted">
              <template v-if="u.isCoach && u.coachHourlyRate != null">
                {{ u.coachHourlyRate }} {{ u.coachHourlyCurrency }}
              </template>
              <template v-else-if="u.isCoach">—</template>
            </td>
            <td>
              <span class="adm-chip" :class="{ off: !u.isActive }">{{ u.isActive ? 'ON' : 'OFF' }}</span>
            </td>
            <td class="actions">
              <button class="adm-btn ghost" type="button" @click="openEdit(u)">{{ t('users.edit') }}</button>
              <button class="adm-btn ghost" type="button" @click="toggle(u)">{{ t('users.toggle') }}</button>
              <button class="adm-btn ghost danger" type="button" @click="hardDelete(u)">{{ t('users.delete') }}</button>
            </td>
          </tr>
          <tr v-if="!users.length && !loading">
            <td colspan="6" class="adm-muted">{{ t('common.empty') }}</td>
          </tr>
        </tbody>
      </table>
    </div>

    <div v-if="modalOpen" class="modal-backdrop" @click.self="closeModal">
      <div class="modal" role="dialog" aria-modal="true">
        <header class="modal-head">
          <h2>{{ t('users.editTitle') }}</h2>
          <button class="adm-btn ghost" type="button" @click="closeModal">×</button>
        </header>
        <p class="adm-muted email">{{ form.email }}</p>
        <p v-if="modalError" class="err">{{ modalError }}</p>

        <div class="modal-grid">
          <label class="adm-label">{{ t('users.name') }}
            <input v-model="form.displayName" class="adm-input" required />
          </label>
          <label class="adm-label">{{ t('users.filterCountry') }}
            <select v-model="form.locationId" class="adm-input">
              <option value="">—</option>
              <option v-for="c in countries" :key="c.id" :value="c.id">{{ c.nameTr || c.nameEn }} ({{ c.code }})</option>
            </select>
          </label>
          <label class="adm-label full">{{ t('users.about') }}
            <textarea v-model="form.aboutText" class="adm-input" rows="3" />
          </label>
          <label class="adm-label">{{ t('users.venue') }}
            <input v-model="form.preferredVenue" class="adm-input" />
          </label>
          <label class="adm-label">{{ t('users.club') }}
            <input v-model="form.club" class="adm-input" />
          </label>
          <label class="chk">
            <input v-model="form.isCoach" type="checkbox" /> {{ t('users.coach') }}
          </label>
          <label class="chk">
            <input v-model="form.isAthlete" type="checkbox" /> {{ t('users.athlete') }}
          </label>
          <label v-if="form.isCoach" class="adm-label">{{ t('users.coachYear') }}
            <input v-model.number="form.coachStartYear" class="adm-input" type="number" :min="1950" :max="yearNow" />
          </label>
          <label v-if="form.isAthlete" class="adm-label">{{ t('users.athleteYear') }}
            <input v-model.number="form.athleteStartYear" class="adm-input" type="number" :min="1950" :max="yearNow" />
          </label>
          <label v-if="form.isCoach" class="adm-label">{{ t('users.rate') }}
            <input v-model.number="form.coachHourlyRate" class="adm-input" type="number" min="0" step="0.01" />
          </label>
          <label v-if="form.isCoach" class="adm-label">{{ t('users.currency') }}
            <input v-model="form.coachHourlyCurrency" class="adm-input" maxlength="3" />
          </label>
          <label class="chk">
            <input v-model="form.isActive" type="checkbox" /> {{ t('users.active') }}
          </label>
          <label class="chk">
            <input v-model="form.emailConfirmed" type="checkbox" /> {{ t('users.emailConfirmed') }}
          </label>
        </div>

        <div class="modal-actions">
          <button class="adm-btn" type="button" :disabled="modalSaving" @click="saveProfile">
            {{ t('users.save') }}
          </button>
          <button
            class="adm-btn ghost danger"
            type="button"
            :disabled="modalSaving"
            @click="hardDelete({ id: form.id, identityUserId: form.identityUserId })"
          >{{ t('users.delete') }}</button>
        </div>

        <hr class="sep" />
        <h3>{{ t('users.passwordSection') }}</h3>
        <div class="modal-grid">
          <label class="adm-label">{{ t('users.newPassword') }}
            <input v-model="form.newPassword" class="adm-input" type="password" autocomplete="new-password" />
          </label>
          <label class="adm-label">{{ t('users.confirmPassword') }}
            <input v-model="form.confirmPassword" class="adm-input" type="password" autocomplete="new-password" />
          </label>
        </div>
        <div class="modal-actions">
          <button class="adm-btn ghost" type="button" :disabled="modalSaving" @click="savePassword">
            {{ t('users.savePassword') }}
          </button>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.filters { display: flex; gap: .75rem; flex-wrap: wrap; align-items: center; }
.search { flex: 1 1 200px; max-width: 280px; }
.filter { min-width: 140px; }
.filter-loc { min-width: 180px; flex: 1 1 180px; }
.toolbar { display: flex; justify-content: flex-end; }
.chk { display: inline-flex; gap: .4rem; align-items: center; font-size: .9rem; }
.actions { display: flex; flex-wrap: wrap; gap: .35rem; }
.err { color: #b84d5c; margin: 0; }
.danger { color: #b84d5c !important; }
.modal-backdrop {
  position: fixed; inset: 0; background: rgba(20, 24, 32, .45);
  display: grid; place-items: center; z-index: 40; padding: 1rem;
}
.modal {
  background: #fff; border-radius: 12px; width: min(720px, 100%);
  max-height: 90vh; overflow: auto; padding: 1.1rem 1.25rem 1.35rem;
  box-shadow: 0 16px 48px rgba(0,0,0,.18);
}
.modal-head { display: flex; justify-content: space-between; align-items: center; gap: .5rem; }
.modal-head h2 { margin: 0; font-size: 1.15rem; }
.email { margin: .25rem 0 0.75rem; }
.modal-grid {
  display: grid; grid-template-columns: 1fr 1fr; gap: .75rem;
}
.modal-grid .full { grid-column: 1 / -1; }
.adm-label { display: flex; flex-direction: column; gap: .3rem; font-size: .85rem; }
.modal-actions { display: flex; gap: .5rem; margin-top: 1rem; flex-wrap: wrap; }
.sep { border: 0; border-top: 1px solid #e6e8ee; margin: 1.25rem 0 1rem; }
h3 { margin: 0 0 .75rem; font-size: 1rem; }
@media (max-width: 640px) {
  .modal-grid { grid-template-columns: 1fr; }
}
.adm-chip.bot { background: rgba(180,90,40,.15); color: #9a4b1a; }
.toolbar { display:flex; flex-wrap:wrap; gap:.6rem; align-items:center; }
</style>
