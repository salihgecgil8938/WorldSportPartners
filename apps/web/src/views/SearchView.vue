<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'
import Pager from '../components/Pager.vue'
import SearchableSelect from '../components/SearchableSelect.vue'
import { todayIso } from '../utils/dates'

const { t, locale } = useI18n()
const sports = ref<any[]>([])
const countries = ref<any[]>([])
const cities = ref<any[]>([])
const sportId = ref('')
const countryId = ref('')
const locationId = ref('')
const level = ref('')
const date = ref(todayIso())
const results = ref<any[]>([])
const page = ref(1)
const pageSize = ref(25)
const total = ref(0)
const totalPages = ref(0)
const error = ref('')
const note = ref('')
/** Skip location reset while applying profile defaults. */
const applyingDefaults = ref(false)

const locName = (l: any) => l ? (locale.value === 'tr' ? l.nameTr : l.nameEn) : ''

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
    return
  }
  if (loc.level === 2) {
    // District → find parent city + country, select city for search.
    for (const c of countries.value) {
      const cs = await api<any[]>(`/api/locations?parentId=${c.id}`)
      for (const city of cs) {
        const ds = await api<any[]>(`/api/locations?parentId=${city.id}`)
        if (ds.some((d) => d.id === loc.id)) {
          countryId.value = c.id
          cities.value = cs
          locationId.value = city.id
          return
        }
      }
    }
    if (loc.parentId) {
      // Fallback: parent is city; load its siblings via country lookup if needed.
      const cityId = loc.parentId as string
      for (const c of countries.value) {
        const cs = await api<any[]>(`/api/locations?parentId=${c.id}`)
        if (cs.some((city) => city.id === cityId)) {
          countryId.value = c.id
          cities.value = cs
          locationId.value = cityId
          return
        }
      }
    }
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
  })
  if (locationId.value) params.set('locationId', locationId.value)
  if (level.value) params.set('level', level.value)
  if (date.value) params.set('date', date.value)
  try {
    const data = await api<any>(`/api/partners/search?${params}`)
    results.value = data.items || []
    total.value = data.total || 0
    totalPages.value = data.totalPages || 0
    if (data.page) page.value = data.page
    if (data.pageSize) pageSize.value = data.pageSize
    if (!results.value.length) note.value = t('search.empty')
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

async function request(toUserProfileId: string) {
  error.value = ''
  note.value = ''
  try {
    const res = await api<any>('/api/partners/requests', {
      method: 'POST',
      body: JSON.stringify({ toUserProfileId, sportId: sportId.value, message: '' }),
    })
    note.value = t('search.requestSent')
    const row = results.value.find((r) => r.profileId === toUserProfileId)
    if (row) {
      row.requestSent = true
      row.pendingRequestId = res.id
    }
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
  { label: '—', value: countryId.value || '' },
  ...cities.value.map((c) => ({ label: locName(c), value: c.id })),
])
const levelOptions = computed(() => [
  { label: '—', value: '' },
  { label: t('levels.beginner'), value: 'beginner' },
  { label: t('levels.intermediate'), value: 'intermediate' },
  { label: t('levels.advanced'), value: 'advanced' },
])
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
        <label class="wsp-label">
          <span>{{ t('search.date') }}</span>
          <input v-model="date" class="wsp-input" type="date" />
        </label>
        <div class="run-wrap">
          <button type="button" class="wsp-btn run" @click="run()">{{ t('search.run') }}</button>
        </div>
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
        <div>
          <strong>{{ r.displayName }}</strong>
          <p class="wsp-muted">
            {{ locName(r.location) }} · {{ r.level }}
            <template v-if="r.preferredVenue"> · {{ r.preferredVenue }}</template>
            <template v-else-if="r.club"> · {{ r.club }}</template>
          </p>
          <p v-if="r.aboutText" class="about">{{ r.aboutText }}</p>
          <p v-if="r.ratings?.ratingCount" class="rating">
            <span class="wsp-chip">★ {{ Number(r.ratings.overallRating).toFixed(1) }} · {{ r.ratings.ratingCount }}</span>
          </p>
        </div>
        <button
          v-if="r.requestSent && r.pendingRequestId"
          type="button"
          class="wsp-btn secondary"
          @click="withdraw(r)"
        >
          {{ t('search.withdraw') }}
        </button>
        <button
          v-else
          type="button"
          class="wsp-btn"
          @click="request(r.profileId)"
        >
          {{ t('search.request') }}
        </button>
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
.filters-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: .85rem .7rem;
  align-items: end;
}
.sport-field {
  grid-column: 1 / 2;
}
.sport-field :deep(.wsp-search-select.p-select) {
  border-color: rgba(95, 158, 148, 0.45);
  background: #fff;
  font-weight: 600;
}
.run-wrap { display: flex; align-items: end; }
.run { white-space: nowrap; min-width: 7.5rem; width: 100%; }
.list { list-style: none; padding: 0; margin: 0; display: grid; gap: .8rem; }
.card {
  display: flex; justify-content: space-between; gap: 1rem; align-items: center; flex-wrap: wrap;
  transition: transform .18s var(--ease-out), box-shadow .18s ease;
}
.card:hover { transform: translateY(-1px); box-shadow: var(--wsp-shadow); }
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
.rating { font-weight: 600; }
@media (max-width: 900px) {
  .filters-grid { grid-template-columns: 1fr 1fr; }
  .sport-field { grid-column: 1 / -1; }
  .run-wrap { grid-column: 1 / -1; }
}
@media (max-width: 560px) {
  .filters-grid { grid-template-columns: 1fr; }
}
</style>
