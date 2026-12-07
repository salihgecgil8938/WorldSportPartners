<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'
import Pager from '../components/Pager.vue'
import SearchableSelect from '../components/SearchableSelect.vue'
import { addDaysIso, todayIso } from '../utils/dates'

const { t, locale } = useI18n()
const sports = ref<any[]>([])
const countries = ref<any[]>([])
const cities = ref<any[]>([])
const sportId = ref('')
const countryId = ref('')
const locationId = ref('')
const level = ref('')
/** Soft date window — on by default (today → +7). */
const dateMatters = ref(true)
const dateFrom = ref(todayIso())
const dateTo = ref(addDaysIso(7))
const results = ref<any[]>([])
const page = ref(1)
const pageSize = ref(25)
const total = ref(0)
const totalPages = ref(0)
const error = ref('')
const note = ref('')
const hint = ref('')
const relaxedDate = ref(false)
const dateMatchCount = ref(0)
/** Skip location reset while applying profile defaults. */
const applyingDefaults = ref(false)

const locName = (l: any) => l ? (locale.value === 'tr' ? l.nameTr : l.nameEn) : ''

function formatDayChip(iso: string) {
  try {
    const [y, m, d] = iso.split('-').map(Number)
    const dt = new Date(y, m - 1, d)
    return dt.toLocaleDateString(locale.value === 'tr' ? 'tr-TR' : 'en-GB', {
      weekday: 'short',
      day: 'numeric',
      month: 'short',
    })
  } catch {
    return iso
  }
}

async function applyProfileDefaults() {
  applyingDefaults.value = true
  try {
    const me = await api<any>('/api/profiles/me')
    if (me.sportProfiles?.[0]?.sportId) {
      sportId.value = me.sportProfiles[0].sportId
    }
    if (me.sportProfiles?.[0]?.level) {
      level.value = me.sportProfiles[0].level
    }
    if (me.location) await hydrateLocation(me.location)
  } catch {
    // No profile yet — keep catalog defaults.
  } finally {
    applyingDefaults.value = false
  }
}

async function hydrateLocation(loc: any) {
  if (loc.level === 0) {
    countryId.value = loc.id
    cities.value = await api(`/api/locations?parentId=${loc.id}`)
    locationId.value = loc.id
    return
  }
  if (loc.level === 1) {
    if (loc.parentId) {
      countryId.value = loc.parentId
      cities.value = await api(`/api/locations?parentId=${loc.parentId}`)
    }
    locationId.value = loc.id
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

watch(dateMatters, (on) => {
  if (on && (!dateFrom.value || !dateTo.value)) {
    dateFrom.value = todayIso()
    dateTo.value = addDaysIso(7)
  }
})

function clearDate() {
  dateMatters.value = false
  hint.value = ''
  run()
}

function broadenToCountry() {
  if (countryId.value) {
    locationId.value = countryId.value
    run()
  }
}

async function run(resetPage = true) {
  error.value = ''
  note.value = ''
  hint.value = ''
  relaxedDate.value = false
  if (!sportId.value) {
    error.value = t('search.sportRequired')
    return
  }
  if (dateMatters.value) {
    if (!dateFrom.value || !dateTo.value) {
      error.value = t('search.dateRangeRequired')
      return
    }
    if (dateTo.value < dateFrom.value) {
      error.value = t('search.dateRangeInvalid')
      return
    }
  }
  if (resetPage) page.value = 1
  const params = new URLSearchParams({
    sportId: sportId.value,
    page: String(page.value),
    pageSize: String(pageSize.value),
  })
  if (locationId.value) params.set('locationId', locationId.value)
  if (level.value) params.set('level', level.value)
  if (dateMatters.value) {
    params.set('dateFrom', dateFrom.value)
    params.set('dateTo', dateTo.value)
  }
  try {
    const data = await api<any>(`/api/partners/search?${params}`)
    results.value = data.items || []
    total.value = data.total || 0
    totalPages.value = data.totalPages || 0
    if (data.page) page.value = data.page
    if (data.pageSize) pageSize.value = data.pageSize
    relaxedDate.value = !!data.relaxedDate
    dateMatchCount.value = data.dateMatchCount || 0

    if (!results.value.length) {
      hint.value = locationId.value
        ? t('search.emptyLocal')
        : t('search.empty')
    } else if (relaxedDate.value) {
      hint.value = t('search.relaxedDate')
    } else if (dateMatters.value && dateMatchCount.value > 0) {
      hint.value = t('search.dateSoftHint', { count: dateMatchCount.value })
    }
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

function roleLabel(roles: any) {
  if (!roles) return t('roles.badgeAthlete')
  if (roles.isCoach && roles.isAthlete) return t('roles.badgeBoth')
  if (roles.isCoach) return t('roles.badgeCoach')
  return t('roles.badgeAthlete')
}

function formatRate(roles: any) {
  if (!roles?.isCoach) return ''
  if (roles.coachHourlyRate == null) return t('coaches.rateOpen')
  return `${roles.coachHourlyRate} ${roles.coachHourlyCurrency || ''}`.trim()
}

async function request(row: any, intent: 'Partner' | 'Lesson' | 'Contact' = 'Partner') {
  error.value = ''
  note.value = ''
  try {
    const res = await api<any>('/api/partners/requests', {
      method: 'POST',
      body: JSON.stringify({
        toUserProfileId: row.profileId,
        sportId: row.sportId || sportId.value,
        intent,
        message: intent === 'Lesson'
          ? t('coaches.lessonMessage')
          : intent === 'Contact'
            ? t('coaches.contactMessage')
            : '',
      }),
    })
    note.value = intent === 'Lesson'
      ? t('coaches.lessonSent')
      : intent === 'Contact'
        ? t('coaches.contactSent')
        : t('search.requestSent')
    row.requestSent = true
    row.pendingRequestId = res.id
  } catch (e: any) {
    error.value = e.message
  }
}

async function withdraw(row: any) {
  if (!row.pendingRequestId) return
  error.value = ''
  note.value = ''
  try {
    await api(`/api/partners/requests/${row.pendingRequestId}/withdraw`, {
      method: 'POST',
      body: '{}',
    })
    note.value = t('search.requestWithdrawn')
    row.requestSent = false
    row.pendingRequestId = null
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

const showBroaden = computed(() =>
  !!countryId.value && locationId.value !== countryId.value && (!results.value.length || relaxedDate.value),
)
</script>

<template>
  <div class="page wsp-stack wsp-rise">
    <header class="banner">
      <img class="banner-media" src="/images/partners-arrival.jpg" alt="" width="1600" height="900" loading="lazy" decoding="async" />
      <div class="banner-veil" aria-hidden="true" />
      <div class="banner-copy">
        <h1>{{ t('search.title') }}</h1>
        <p>{{ t('search.sub') }}</p>
      </div>
    </header>

    <div class="wsp-panel filters">
      <div class="primary-label">{{ t('search.primaryFilters') }}</div>
      <div class="filters-grid">
        <label class="wsp-label sport-field">
          <span>{{ t('profile.sport') }}</span>
          <SearchableSelect v-model="sportId" :options="sportOptions" :placeholder="t('search.pickSport')" />
        </label>
        <label class="wsp-label">
          <span>{{ t('profile.country') }}</span>
          <SearchableSelect v-model="countryId" :options="countryOptions" show-clear />
        </label>
        <label class="wsp-label">
          <span>{{ t('profile.city') }}</span>
          <SearchableSelect v-model="locationId" :options="cityOptions" show-clear />
        </label>
        <label class="wsp-label">
          <span>{{ t('profile.level') }}</span>
          <SearchableSelect v-model="level" :options="levelOptions" show-clear />
        </label>
      </div>

      <div class="date-block">
        <div class="date-head">
          <span class="date-title">{{ t('search.dateWindow') }}</span>
          <label class="date-toggle">
            <input v-model="dateMatters" type="checkbox" />
            <span>{{ dateMatters ? t('search.dateSoftOn') : t('search.dateDoesNotMatter') }}</span>
          </label>
        </div>
        <div v-if="dateMatters" class="date-row">
          <label class="wsp-label">
            <span>{{ t('search.dateFrom') }}</span>
            <input v-model="dateFrom" class="wsp-input" type="date" />
          </label>
          <label class="wsp-label">
            <span>{{ t('search.dateTo') }}</span>
            <input v-model="dateTo" class="wsp-input" type="date" />
          </label>
          <button type="button" class="wsp-btn secondary soft-off" @click="clearDate">
            {{ t('search.dateDoesNotMatter') }}
          </button>
        </div>
        <p v-else class="date-off-hint wsp-muted">{{ t('search.dateOffHint') }}</p>
      </div>

      <div class="run-wrap">
        <button type="button" class="wsp-btn run" @click="run()">{{ t('search.run') }}</button>
      </div>
    </div>

    <p v-if="error" class="wsp-err">{{ error }}</p>
    <p v-if="note" class="wsp-ok">{{ note }}</p>

    <div v-if="hint" class="hint-bar">
      <p>{{ hint }}</p>
      <div class="hint-actions">
        <button
          v-if="dateMatters && (relaxedDate || !results.length)"
          type="button"
          class="wsp-btn secondary"
          @click="clearDate"
        >
          {{ t('search.dateDoesNotMatter') }}
        </button>
        <button
          v-if="showBroaden"
          type="button"
          class="wsp-btn secondary"
          @click="broadenToCountry"
        >
          {{ t('search.broadenCountry') }}
        </button>
      </div>
    </div>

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
            <span v-if="r.matchedDate" class="wsp-chip match">{{ t('search.matchedDate') }}</span>
          </div>
          <p class="wsp-muted">
            {{ locName(r.location) }} · {{ r.level }}
            <template v-if="r.preferredVenue"> · {{ r.preferredVenue }}</template>
            <template v-else-if="r.club"> · {{ r.club }}</template>
          </p>
          <p v-if="r.roles?.isCoach" class="rate-line">
            <span class="wsp-chip rate">{{ formatRate(r.roles) }}</span>
          </p>
          <p v-if="r.aboutText" class="about">{{ r.aboutText }}</p>
          <div v-if="r.availabilityDays?.length" class="chips" :aria-label="t('search.availabilityDays')">
            <span v-for="d in r.availabilityDays" :key="d" class="day-chip">{{ formatDayChip(d) }}</span>
          </div>
          <p v-if="r.ratings?.ratingCount" class="rating">
            <span class="wsp-chip">★ {{ Number(r.ratings.overallRating).toFixed(1) }} · {{ r.ratings.ratingCount }}</span>
          </p>
        </div>
        <div class="actions">
          <button
            v-if="r.requestSent && r.pendingRequestId"
            type="button"
            class="wsp-btn secondary"
            @click="withdraw(r)"
          >
            {{ t('search.withdraw') }}
          </button>
          <template v-else-if="r.roles?.isCoach">
            <button type="button" class="wsp-btn" @click="request(r, 'Lesson')">{{ t('coaches.lessonCta') }}</button>
            <button type="button" class="wsp-btn secondary" @click="request(r, 'Contact')">{{ t('coaches.contactCta') }}</button>
            <button
              v-if="r.roles?.isAthlete"
              type="button"
              class="wsp-btn secondary"
              @click="request(r, 'Partner')"
            >
              {{ t('search.request') }}
            </button>
          </template>
          <button
            v-else
            type="button"
            class="wsp-btn"
            @click="request(r, 'Partner')"
          >
            {{ t('search.request') }}
          </button>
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
  object-fit: cover; object-position: center 32%; z-index: 0;
}
.banner-veil {
  position: absolute; inset: 0; z-index: 1;
  background: linear-gradient(95deg, rgba(247,251,250,.95) 0%, rgba(247,251,250,.74) 42%, rgba(247,251,250,.24) 100%);
}
.banner-copy { position: relative; z-index: 2; padding: clamp(1.2rem, 3vw, 1.6rem); max-width: 36rem; }
h1 { margin: 0 0 .35rem; font-size: clamp(1.5rem, 3vw, 1.85rem); }
.banner-copy p { margin: 0; color: var(--wsp-muted); line-height: 1.55; }
.filters { display: grid; gap: 1rem; }
.primary-label {
  font-size: .72rem;
  font-weight: 650;
  letter-spacing: .08em;
  text-transform: uppercase;
  color: var(--wsp-accent-strong);
}
.filters-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: .85rem .7rem;
  align-items: end;
}
.sport-field :deep(.wsp-search-select.p-select) {
  border-color: rgba(95, 158, 148, 0.45);
  background: #fff;
  font-weight: 600;
}
.date-block {
  display: grid;
  gap: .65rem;
  padding: .85rem 1rem;
  border-radius: calc(var(--wsp-radius) - 2px);
  background: linear-gradient(180deg, rgba(234,243,241,.9), rgba(247,251,250,.7));
  border: 1px solid rgba(95, 158, 148, 0.18);
}
.date-head {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: .6rem;
}
.date-title { font-weight: 650; }
.date-toggle {
  display: inline-flex;
  align-items: center;
  gap: .45rem;
  font-size: .92rem;
  cursor: pointer;
  user-select: none;
}
.date-row {
  display: grid;
  grid-template-columns: 1fr 1fr auto;
  gap: .7rem;
  align-items: end;
}
.date-off-hint { margin: 0; font-size: .9rem; }
.soft-off { white-space: nowrap; }
.run-wrap { display: flex; justify-content: flex-end; }
.run { white-space: nowrap; min-width: 7.5rem; }
.hint-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: .75rem;
  padding: .85rem 1rem;
  border-radius: var(--wsp-radius);
  background: #f3f7f6;
  border: 1px solid rgba(36, 48, 60, 0.08);
}
.hint-bar p { margin: 0; color: var(--wsp-ink); line-height: 1.45; }
.hint-actions { display: flex; flex-wrap: wrap; gap: .5rem; }
.list { list-style: none; padding: 0; margin: 0; display: grid; gap: .8rem; }
.card {
  display: flex; justify-content: space-between; gap: 1rem; align-items: center; flex-wrap: wrap;
  transition: transform .18s var(--ease-out), box-shadow .18s ease;
}
.card:hover { transform: translateY(-1px); box-shadow: var(--wsp-shadow); }
.card-body { flex: 1; min-width: min(100%, 16rem); }
.card-top { display: flex; flex-wrap: wrap; align-items: center; gap: .45rem; }
.card p { margin: .3rem 0 0; }
.about {
  max-width: 42rem;
  color: var(--wsp-ink);
  font-size: .92rem;
  line-height: 1.45;
  display: -webkit-box;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
  overflow: hidden;
}
.chips {
  display: flex;
  flex-wrap: wrap;
  gap: .35rem;
  margin-top: .55rem;
}
.day-chip {
  display: inline-flex;
  align-items: center;
  padding: .22rem .55rem;
  border-radius: .45rem;
  font-size: .78rem;
  font-weight: 600;
  color: #1f3d38;
  background: rgba(95, 158, 148, 0.16);
  border: 1px solid rgba(95, 158, 148, 0.28);
}
.match {
  background: rgba(95, 158, 148, 0.2);
  color: #1f3d38;
}
.rating { font-weight: 600; }
.role { background: rgba(95, 158, 148, 0.18); color: #1f3d38; }
.rate { font-weight: 650; }
.rate-line { margin-top: .4rem; }
.actions { display: flex; flex-wrap: wrap; gap: .5rem; }
@media (max-width: 980px) {
  .filters-grid { grid-template-columns: 1fr 1fr; }
  .date-row { grid-template-columns: 1fr 1fr; }
  .soft-off { grid-column: 1 / -1; }
}
@media (max-width: 560px) {
  .filters-grid { grid-template-columns: 1fr; }
  .date-row { grid-template-columns: 1fr; }
}
</style>
