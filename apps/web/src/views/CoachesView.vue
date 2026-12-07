<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'
import Pager from '../components/Pager.vue'
import SearchableSelect from '../components/SearchableSelect.vue'

const { t, locale } = useI18n()
const sports = ref<any[]>([])
const countries = ref<any[]>([])
const cities = ref<any[]>([])
const sportId = ref('')
const countryId = ref('')
const locationId = ref('')
const level = ref('')
const rateMin = ref('')
const rateMax = ref('')
const currency = ref('')
const sort = ref('rating')
const results = ref<any[]>([])
const page = ref(1)
const pageSize = ref(25)
const total = ref(0)
const totalPages = ref(0)
const error = ref('')
const note = ref('')
const applyingDefaults = ref(false)

const locName = (l: any) => (l ? (locale.value === 'tr' ? l.nameTr : l.nameEn) : '')

function roleLabel(roles: any) {
  if (!roles) return ''
  if (roles.isCoach && roles.isAthlete) return t('roles.badgeBoth')
  if (roles.isCoach) return t('roles.badgeCoach')
  return t('roles.badgeAthlete')
}

function formatRate(roles: any) {
  if (!roles?.coachHourlyRate && roles?.coachHourlyRate !== 0) return t('coaches.rateOpen')
  return `${roles.coachHourlyRate} ${roles.coachHourlyCurrency || ''}`.trim()
}

function experienceYears(startYear?: number | null) {
  if (!startYear) return ''
  const y = new Date().getFullYear() - startYear
  return y <= 0 ? t('roles.experienceNew') : t('roles.experienceYears', { n: y })
}

async function applyProfileDefaults() {
  applyingDefaults.value = true
  try {
    const me = await api<any>('/api/profiles/me')
    if (me.sportProfiles?.[0]?.sportId) sportId.value = me.sportProfiles[0].sportId
    if (me.location) {
      if (me.location.level === 0) {
        countryId.value = me.location.id
        cities.value = await api(`/api/locations?parentId=${me.location.id}`)
        locationId.value = me.location.id
      } else if (me.location.level === 1) {
        if (me.location.parentId) {
          countryId.value = me.location.parentId
          cities.value = await api(`/api/locations?parentId=${me.location.parentId}`)
        }
        locationId.value = me.location.id
      }
    }
  } catch {
    /* no profile */
  } finally {
    applyingDefaults.value = false
  }
}

onMounted(async () => {
  sports.value = await api('/api/sports')
  countries.value = await api('/api/locations?level=0')
  if (sports.value[0]) sportId.value = sports.value[0].id
  await applyProfileDefaults()
  if (sportId.value) await run()
})

watch(countryId, async (id) => {
  if (applyingDefaults.value) return
  cities.value = id ? await api(`/api/locations?parentId=${id}`) : []
  locationId.value = id || ''
})

async function run(resetPage = true) {
  error.value = ''
  note.value = ''
  if (!sportId.value) {
    error.value = t('search.sportRequired')
    return
  }
  if (resetPage) page.value = 1
  const params = new URLSearchParams({
    sportId: sportId.value,
    page: String(page.value),
    pageSize: String(pageSize.value),
    sort: sort.value,
  })
  if (locationId.value) params.set('locationId', locationId.value)
  if (level.value) params.set('level', level.value)
  if (rateMin.value !== '') params.set('rateMin', String(rateMin.value))
  if (rateMax.value !== '') params.set('rateMax', String(rateMax.value))
  if (currency.value) params.set('currency', currency.value)
  try {
    const data = await api<any>(`/api/partners/coaches?${params}`)
    results.value = data.items || []
    total.value = data.total || 0
    totalPages.value = data.totalPages || 0
    if (data.page) page.value = data.page
    if (data.pageSize) pageSize.value = data.pageSize
  } catch (e: any) {
    error.value = e.message
  }
}

function onPage(p: number) {
  page.value = p
  run(false)
}

function onPageSize(size: number) {
  if (size === pageSize.value) return
  pageSize.value = size
  run(true)
}

async function sendRequest(row: any, intent: 'Lesson' | 'Contact') {
  error.value = ''
  note.value = ''
  try {
    const res = await api<any>('/api/partners/requests', {
      method: 'POST',
      body: JSON.stringify({
        toUserProfileId: row.profileId,
        sportId: row.sportId || sportId.value,
        intent,
        message: intent === 'Lesson' ? t('coaches.lessonMessage') : t('coaches.contactMessage'),
      }),
    })
    note.value = intent === 'Lesson' ? t('coaches.lessonSent') : t('coaches.contactSent')
    row.requestSent = true
    row.pendingRequestId = res.id
    row.pendingIntent = intent
  } catch (e: any) {
    error.value = e.message
  }
}

async function withdraw(row: any) {
  if (!row.pendingRequestId) return
  error.value = ''
  note.value = ''
  try {
    await api(`/api/partners/requests/${row.pendingRequestId}/withdraw`, { method: 'POST', body: '{}' })
    note.value = t('search.requestWithdrawn')
    row.requestSent = false
    row.pendingRequestId = null
    row.pendingIntent = null
  } catch (e: any) {
    error.value = e.message
  }
}

const sportOptions = computed(() => sports.value.map((s) => ({ label: s.name, value: s.id })))
const countryOptions = computed(() => [
  { label: '—', value: '' },
  ...countries.value.map((c) => ({ label: locName(c), value: c.id })),
])
const cityOptions = computed(() => [
  { label: t('search.anyCity'), value: countryId.value || '' },
  ...cities.value.map((c) => ({ label: locName(c), value: c.id })),
])
const levelOptions = computed(() => [
  { label: '—', value: '' },
  { label: t('levels.beginner'), value: 'beginner' },
  { label: t('levels.intermediate'), value: 'intermediate' },
  { label: t('levels.advanced'), value: 'advanced' },
])
const currencyOptions = computed(() => [
  { label: t('coaches.anyCurrency'), value: '' },
  { label: 'TRY', value: 'TRY' },
  { label: 'EUR', value: 'EUR' },
  { label: 'USD', value: 'USD' },
  { label: 'GBP', value: 'GBP' },
])
const sortOptions = computed(() => [
  { label: t('coaches.sortRating'), value: 'rating' },
  { label: t('coaches.sortRateAsc'), value: 'rate_asc' },
  { label: t('coaches.sortRateDesc'), value: 'rate_desc' },
  { label: t('coaches.sortExperience'), value: 'experience' },
  { label: t('coaches.sortName'), value: 'name' },
])
</script>

<template>
  <div class="page wsp-stack wsp-rise">
    <header class="banner">
      <img class="banner-media" src="/images/atmosphere-paddle.jpg" alt="" width="1200" height="900" loading="lazy" decoding="async" />
      <div class="banner-veil" aria-hidden="true" />
      <div class="banner-copy">
        <h1>{{ t('coaches.title') }}</h1>
        <p>{{ t('coaches.sub') }}</p>
      </div>
    </header>

    <div class="wsp-panel filters">
      <div class="filters-grid">
        <label class="wsp-label">{{ t('profile.sport') }}
          <SearchableSelect v-model="sportId" :options="sportOptions" />
        </label>
        <label class="wsp-label">{{ t('profile.country') }}
          <SearchableSelect v-model="countryId" :options="countryOptions" show-clear />
        </label>
        <label class="wsp-label">{{ t('profile.city') }}
          <SearchableSelect v-model="locationId" :options="cityOptions" show-clear />
        </label>
        <label class="wsp-label">{{ t('profile.level') }}
          <SearchableSelect v-model="level" :options="levelOptions" show-clear />
        </label>
        <label class="wsp-label">{{ t('coaches.rateMin') }}
          <input v-model="rateMin" class="wsp-input" type="number" min="0" step="1" />
        </label>
        <label class="wsp-label">{{ t('coaches.rateMax') }}
          <input v-model="rateMax" class="wsp-input" type="number" min="0" step="1" />
        </label>
        <label class="wsp-label">{{ t('roles.currency') }}
          <SearchableSelect v-model="currency" :options="currencyOptions" show-clear />
        </label>
        <label class="wsp-label">{{ t('coaches.sort') }}
          <SearchableSelect v-model="sort" :options="sortOptions" />
        </label>
      </div>
      <div class="run-wrap">
        <button type="button" class="wsp-btn run" @click="run()">{{ t('coaches.run') }}</button>
      </div>
    </div>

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

    <ul v-if="results.length" class="list">
      <li v-for="r in results" :key="r.profileId" class="wsp-panel card">
        <div class="card-body">
          <div class="card-top">
            <strong>{{ r.displayName }}</strong>
            <span class="wsp-chip role">{{ roleLabel(r.roles) }}</span>
          </div>
          <p class="wsp-muted">
            {{ locName(r.location) }} · {{ r.level }}
            <template v-if="r.preferredVenue"> · {{ r.preferredVenue }}</template>
          </p>
          <p class="meta-line">
            <span class="wsp-chip rate">{{ formatRate(r.roles) }}</span>
            <span v-if="r.roles?.coachStartYear" class="wsp-chip">{{ experienceYears(r.roles.coachStartYear) }}</span>
          </p>
          <p v-if="r.aboutText" class="about">{{ r.aboutText }}</p>
        </div>
        <div class="actions">
          <template v-if="r.requestSent && r.pendingRequestId">
            <button type="button" class="wsp-btn secondary" @click="withdraw(r)">{{ t('search.withdraw') }}</button>
          </template>
          <template v-else>
            <button type="button" class="wsp-btn" @click="sendRequest(r, 'Lesson')">{{ t('coaches.lessonCta') }}</button>
            <button type="button" class="wsp-btn secondary" @click="sendRequest(r, 'Contact')">{{ t('coaches.contactCta') }}</button>
          </template>
        </div>
      </li>
    </ul>
    <p v-else-if="!error" class="wsp-empty">{{ t('coaches.empty') }}</p>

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
.banner {
  position: relative;
  min-height: clamp(150px, 22vw, 210px);
  overflow: hidden;
  border-radius: var(--wsp-radius);
  isolation: isolate;
  display: grid;
  align-items: end;
  box-shadow: var(--wsp-shadow-sm);
}
.banner-media {
  position: absolute; inset: 0; width: 100%; height: 100%;
  object-fit: cover; object-position: 55% 40%; z-index: 0;
}
.banner-veil {
  position: absolute; inset: 0; z-index: 1;
  background: linear-gradient(95deg, rgba(247,251,250,.95) 0%, rgba(247,251,250,.74) 42%, rgba(247,251,250,.24) 100%);
}
.banner-copy { position: relative; z-index: 2; padding: clamp(1.2rem, 3vw, 1.6rem); max-width: 36rem; }
h1 { margin: 0 0 .35rem; font-size: clamp(1.5rem, 3vw, 1.85rem); }
.banner-copy p { margin: 0; color: var(--wsp-muted); line-height: 1.55; }
.filters { display: grid; gap: 1rem; }
.filters-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: .85rem .7rem;
}
.run-wrap { display: flex; justify-content: flex-end; }
.run { min-width: 7.5rem; }
.list { list-style: none; padding: 0; margin: 0; display: grid; gap: .8rem; }
.card {
  display: flex; justify-content: space-between; gap: 1rem; align-items: center; flex-wrap: wrap;
}
.card-body { flex: 1; min-width: min(100%, 16rem); }
.card-top { display: flex; flex-wrap: wrap; align-items: center; gap: .45rem; }
.card p { margin: .3rem 0 0; }
.meta-line { display: flex; flex-wrap: wrap; gap: .4rem; }
.role { background: rgba(95, 158, 148, 0.18); color: #1f3d38; }
.rate { font-weight: 650; }
.about {
  max-width: 42rem;
  font-size: .92rem;
  line-height: 1.45;
  display: -webkit-box;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
  overflow: hidden;
}
.actions { display: flex; flex-wrap: wrap; gap: .5rem; }
@media (max-width: 980px) {
  .filters-grid { grid-template-columns: 1fr 1fr; }
}
@media (max-width: 560px) {
  .filters-grid { grid-template-columns: 1fr; }
}
</style>
