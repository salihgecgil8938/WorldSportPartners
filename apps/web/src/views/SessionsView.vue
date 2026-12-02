<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'
import Pager from '../components/Pager.vue'
import SearchableSelect from '../components/SearchableSelect.vue'
import { todayIso } from '../utils/dates'

const { t } = useI18n()
const sessions = ref<any[]>([])
const partnerships = ref<any[]>([])
const page = ref(1)
const pageSize = ref(25)
const total = ref(0)
const totalPages = ref(0)
const error = ref('')
const note = ref('')

const partnerRequestId = ref('')
const sessionDate = ref(todayIso())
const venueName = ref('')

const ratingFor = ref<string | null>(null)
const reliability = ref(5)
const skillMatch = ref(5)
const sportsmanship = ref(5)
const communication = ref(5)
const comment = ref('')

async function loadPartnerships() {
  const data = await api<any>('/api/partners/requests?status=Accepted&page=1&pageSize=100')
  partnerships.value = data.items || []
}

async function loadSessions() {
  const params = new URLSearchParams({
    page: String(page.value),
    pageSize: String(pageSize.value),
  })
  const data = await api<any>(`/api/sessions?${params}`)
  sessions.value = data.items || []
  total.value = data.total || 0
  totalPages.value = data.totalPages || 0
  if (data.page) page.value = data.page
  if (data.pageSize) pageSize.value = data.pageSize
}

async function load() {
  error.value = ''
  try {
    await Promise.all([loadPartnerships(), loadSessions()])
  } catch (e: any) {
    error.value = e.message
  }
}

onMounted(load)

function onPage(p: number) {
  page.value = p
  loadSessions().catch((e: any) => { error.value = e.message })
}

function onPageSize(size: number) {
  if (size === pageSize.value) return
  pageSize.value = size
  page.value = 1
  loadSessions().catch((e: any) => { error.value = e.message })
}

async function createSession() {
  error.value = ''
  note.value = ''
  try {
    await api('/api/sessions', {
      method: 'POST',
      body: JSON.stringify({
        partnerRequestId: partnerRequestId.value,
        sessionDate: sessionDate.value,
        venueName: venueName.value || null,
        locationId: null,
      }),
    })
    note.value = t('sessions.created')
    partnerRequestId.value = ''
    sessionDate.value = todayIso()
    venueName.value = ''
    page.value = 1
    await load()
  } catch (e: any) {
    error.value = e.message
  }
}

async function confirm(id: string) {
  try {
    await api(`/api/sessions/${id}/confirm`, { method: 'POST', body: '{}' })
    note.value = t('sessions.confirmed')
    await loadSessions()
  } catch (e: any) {
    error.value = e.message
  }
}

async function submitRating() {
  if (!ratingFor.value) return
  error.value = ''
  try {
    await api(`/api/sessions/${ratingFor.value}/rate`, {
      method: 'POST',
      body: JSON.stringify({
        reliability: reliability.value,
        skillMatch: skillMatch.value,
        sportsmanship: sportsmanship.value,
        communication: communication.value,
        comment: comment.value || null,
      }),
    })
    note.value = t('sessions.rated')
    ratingFor.value = null
    comment.value = ''
    await loadSessions()
  } catch (e: any) {
    error.value = e.message
  }
}

const partnershipOptions = computed(() =>
  partnerships.value.map((p) => ({
    label: `${p.direction === 'outgoing' ? p.to.displayName : p.from.displayName} · ${p.sport.name}`,
    value: p.id,
  })),
)
</script>

<template>
  <div class="page wsp-stack wsp-rise">
    <header class="wsp-page-head">
      <h1>{{ t('sessions.title') }}</h1>
      <p>{{ t('sessions.sub') }}</p>
    </header>

    <form class="wsp-panel wsp-stack create" @submit.prevent="createSession">
      <h2>{{ t('sessions.new') }}</h2>
      <label class="wsp-label">{{ t('sessions.partnership') }}
        <SearchableSelect
          v-model="partnerRequestId"
          :options="partnershipOptions"
          :placeholder="t('sessions.pickPartnership')"
          show-clear
        />
      </label>
      <div class="row2">
        <label class="wsp-label">{{ t('sessions.date') }}
          <input v-model="sessionDate" class="wsp-input" type="date" required />
        </label>
        <label class="wsp-label">{{ t('sessions.venue') }}
          <input v-model="venueName" class="wsp-input" :placeholder="t('sessions.venuePh')" />
        </label>
      </div>
      <button class="wsp-btn" type="submit">{{ t('sessions.create') }}</button>
    </form>

    <p v-if="error" class="wsp-err">{{ error }}</p>
    <p v-if="note" class="wsp-ok">{{ note }}</p>

    <Pager
      v-if="total > 0"
      :page="page"
      :page-size="pageSize"
      :total-pages="totalPages"
      :total="total"
      @update:page="onPage"
      @update:page-size="onPageSize"
    />

    <ul v-if="sessions.length" class="list">
      <li v-for="s in sessions" :key="s.id" class="wsp-panel card">
        <div>
          <strong>{{ s.partner?.displayName }}</strong>
          <p class="wsp-muted">
            {{ s.sessionDate }} · {{ s.sport?.name }}
            <template v-if="s.venueName"> · {{ s.venueName }}</template>
          </p>
          <p class="status">
            <span class="wsp-chip" :class="s.myConfirmed ? 'ok' : 'pending'">{{ t('sessions.you') }}: {{ s.myConfirmed ? t('sessions.yes') : t('sessions.waiting') }}</span>
            <span class="wsp-chip" :class="s.otherConfirmed ? 'ok' : 'pending'">{{ t('sessions.partner') }}: {{ s.otherConfirmed ? t('sessions.yes') : t('sessions.waiting') }}</span>
          </p>
        </div>
        <div class="actions">
          <button v-if="!s.myConfirmed" type="button" class="wsp-btn" @click="confirm(s.id)">{{ t('sessions.confirm') }}</button>
          <button v-if="s.canRate" type="button" class="wsp-btn ghost" @click="ratingFor = s.id">{{ t('sessions.rate') }}</button>
          <span v-if="s.alreadyRated" class="wsp-chip ok">{{ t('sessions.alreadyRated') }}</span>
        </div>
      </li>
    </ul>
    <p v-else class="wsp-empty">{{ t('sessions.sub') }}</p>

    <Pager
      v-if="total > 0"
      :page="page"
      :page-size="pageSize"
      :total-pages="totalPages"
      :total="total"
      @update:page="onPage"
      @update:page-size="onPageSize"
    />

    <form v-if="ratingFor" class="wsp-panel wsp-stack rate" @submit.prevent="submitRating">
      <h2>{{ t('sessions.rateTitle') }}</h2>
      <p class="wsp-muted">{{ t('sessions.rateHint') }}</p>
      <div class="score-grid">
        <label class="wsp-label">{{ t('ratings.reliability') }}
          <input v-model.number="reliability" class="wsp-input" type="number" min="1" max="5" required />
        </label>
        <label class="wsp-label">{{ t('ratings.skillMatch') }}
          <input v-model.number="skillMatch" class="wsp-input" type="number" min="1" max="5" required />
        </label>
        <label class="wsp-label">{{ t('ratings.sportsmanship') }}
          <input v-model.number="sportsmanship" class="wsp-input" type="number" min="1" max="5" required />
        </label>
        <label class="wsp-label">{{ t('ratings.communication') }}
          <input v-model.number="communication" class="wsp-input" type="number" min="1" max="5" required />
        </label>
      </div>
      <label class="wsp-label">{{ t('sessions.comment') }}
        <input v-model="comment" class="wsp-input" />
      </label>
      <div class="wsp-row">
        <button class="wsp-btn" type="submit">{{ t('sessions.submitRating') }}</button>
        <button class="wsp-btn ghost" type="button" @click="ratingFor = null">{{ t('sessions.cancel') }}</button>
      </div>
    </form>
  </div>
</template>

<style scoped>
h2 { margin: 0; font-size: 1.18rem; }
.create, .rate { max-width: 680px; }
.row2, .score-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(160px, 1fr));
  gap: .85rem;
}
.list { list-style: none; padding: 0; margin: 0; display: grid; gap: .8rem; }
.card {
  display: flex;
  justify-content: space-between;
  gap: 1rem;
  flex-wrap: wrap;
  align-items: center;
}
.card p { margin: .35rem 0 0; }
.status { display: flex; flex-wrap: wrap; gap: .4rem; }
.actions { display: flex; flex-wrap: wrap; gap: .5rem; align-items: center; }
</style>
