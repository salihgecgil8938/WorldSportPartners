<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'
import SearchableSelect from '../components/SearchableSelect.vue'
import { addDaysIso, todayIso } from '../utils/dates'

const { t, locale } = useI18n()
const displayName = ref('')
const preferredVenue = ref('')
const aboutText = ref('')
const countryId = ref('')
const cityId = ref('')
const districtId = ref('')
const sportId = ref('')
const level = ref('intermediate')
const club = ref('')
const availability = ref('')
const countries = ref<any[]>([])
const cities = ref<any[]>([])
const districts = ref<any[]>([])
const sports = ref<any[]>([])
const availabilities = ref<any[]>([])
const ratings = ref<any>(null)
const message = ref('')
const error = ref('')
const isNewProfile = ref(true)

const avCountryId = ref('')
const avCityId = ref('')
const avDistrictId = ref('')
const avCities = ref<any[]>([])
const avDistricts = ref<any[]>([])
const avFrom = ref(todayIso())
const avTo = ref(addDaysIso(7))
const avVenue = ref('')
const avNote = ref('')
/** Avoid clearing city/district while loading profile location. */
const applyingLocation = ref(false)

const locName = (l: any) => (locale.value === 'tr' ? l.nameTr : l.nameEn)

onMounted(async () => {
  sports.value = await api('/api/sports')
  countries.value = await api('/api/locations?level=0')
  if (sports.value.length) sportId.value = sports.value[0].id
  try {
    const me = await api<any>('/api/profiles/me')
    isNewProfile.value = false
    displayName.value = me.displayName || ''
    preferredVenue.value = me.preferredVenue || ''
    aboutText.value = me.aboutText || ''
    ratings.value = me.ratings || null
    availabilities.value = me.availabilities || []
    if (me.sportProfiles?.[0]) {
      const sp = me.sportProfiles[0]
      sportId.value = sp.sportId
      level.value = sp.level || 'intermediate'
      club.value = sp.club || ''
      availability.value = sp.availability || ''
    }
    if (me.location) await hydrateLocation(me.location)
  } catch {
    isNewProfile.value = true
  }
})

async function hydrateLocation(loc: any) {
  applyingLocation.value = true
  try {
    if (loc.level === 0) {
      countryId.value = loc.id
      cities.value = await api(`/api/locations?parentId=${loc.id}`)
    } else if (loc.level === 1) {
      if (loc.parentId) {
        countryId.value = loc.parentId
        cities.value = await api(`/api/locations?parentId=${loc.parentId}`)
      }
      cityId.value = loc.id
      districts.value = await api(`/api/locations?parentId=${loc.id}`)
    } else if (loc.level === 2) {
      for (const c of countries.value) {
        const cs = await api<any[]>(`/api/locations?parentId=${c.id}`)
        for (const city of cs) {
          const ds = await api<any[]>(`/api/locations?parentId=${city.id}`)
          if (ds.some((d) => d.id === loc.id)) {
            countryId.value = c.id
            cities.value = cs
            cityId.value = city.id
            districts.value = ds
            districtId.value = loc.id
            return
          }
        }
      }
    }
  } finally {
    applyingLocation.value = false
  }
}

watch(countryId, async (id) => {
  if (applyingLocation.value) return
  cities.value = id ? await api(`/api/locations?parentId=${id}`) : []
  cityId.value = ''
  districts.value = []
  districtId.value = ''
})

watch(cityId, async (id) => {
  if (applyingLocation.value) return
  districts.value = id ? await api(`/api/locations?parentId=${id}`) : []
  districtId.value = ''
})

watch(avCountryId, async (id) => {
  avCities.value = id ? await api(`/api/locations?parentId=${id}`) : []
  avCityId.value = ''
  avDistricts.value = []
  avDistrictId.value = ''
})

watch(avCityId, async (id) => {
  avDistricts.value = id ? await api(`/api/locations?parentId=${id}`) : []
  avDistrictId.value = ''
})

async function save() {
  error.value = ''
  message.value = ''
  const about = aboutText.value.trim()
  if (about.length < 20) {
    error.value = t('profile.aboutRequired')
    return
  }
  try {
    const me = await api<any>('/api/profiles/me', {
      method: 'PUT',
      body: JSON.stringify({
        displayName: displayName.value,
        locationId: districtId.value || cityId.value || countryId.value || null,
        preferredVenue: preferredVenue.value || null,
        aboutText: about,
        sportId: sportId.value,
        level: level.value,
        club: club.value,
        availability: availability.value,
      }),
    })
    isNewProfile.value = false
    aboutText.value = me.aboutText || about
    ratings.value = me.ratings || ratings.value
    availabilities.value = me.availabilities || availabilities.value
    message.value = t('profile.saved')
  } catch (e: any) {
    error.value = e.message
  }
}

async function addAvailability() {
  error.value = ''
  message.value = ''
  const locationId = avDistrictId.value || avCityId.value || avCountryId.value
  if (!locationId || !avFrom.value || !avTo.value) {
    error.value = t('profile.availabilityRequired')
    return
  }
  try {
    await api('/api/profiles/me/availabilities', {
      method: 'POST',
      body: JSON.stringify({
        locationId,
        fromDate: avFrom.value,
        toDate: avTo.value,
        venueName: avVenue.value || null,
        note: avNote.value || null,
      }),
    })
    const me = await api<any>('/api/profiles/me')
    availabilities.value = me.availabilities || []
    avFrom.value = todayIso()
    avTo.value = addDaysIso(7)
    avVenue.value = ''
    avNote.value = ''
    message.value = t('profile.availabilityAdded')
  } catch (e: any) {
    error.value = e.message
  }
}

async function removeAvailability(id: string) {
  try {
    await api(`/api/profiles/me/availabilities/${id}`, { method: 'DELETE' })
    availabilities.value = availabilities.value.filter((a) => a.id !== id)
  } catch (e: any) {
    error.value = e.message
  }
}

const countryOptions = computed(() => [
  { label: '—', value: '' },
  ...countries.value.map((c) => ({ label: locName(c), value: c.id })),
])
const cityOptions = computed(() => [
  { label: '—', value: '' },
  ...cities.value.map((c) => ({ label: locName(c), value: c.id })),
])
const districtOptions = computed(() => [
  { label: '—', value: '' },
  ...districts.value.map((d) => ({ label: locName(d), value: d.id })),
])
const sportOptions = computed(() => sports.value.map((s) => ({ label: s.name, value: s.id })))
const levelOptions = computed(() => [
  { label: t('levels.beginner'), value: 'beginner' },
  { label: t('levels.intermediate'), value: 'intermediate' },
  { label: t('levels.advanced'), value: 'advanced' },
])
const avCountryOptions = countryOptions
const avCityOptions = computed(() => [
  { label: '—', value: '' },
  ...avCities.value.map((c) => ({ label: locName(c), value: c.id })),
])
const avDistrictOptions = computed(() => [
  { label: '—', value: '' },
  ...avDistricts.value.map((d) => ({ label: locName(d), value: d.id })),
])
</script>

<template>
  <div class="page wsp-stack wsp-rise">
    <header class="banner">
      <img class="banner-media" src="/images/atmosphere-paddle.jpg" alt="" width="1200" height="900" loading="lazy" decoding="async" />
      <div class="banner-veil" aria-hidden="true" />
      <div class="banner-copy">
        <h1>{{ t('profile.title') }}</h1>
        <p>{{ t('profile.hint') }}</p>
      </div>
    </header>

    <section v-if="ratings && ratings.ratingCount > 0" class="wsp-panel ratings">
      <h2>{{ t('ratings.title') }}</h2>
      <p class="overall">{{ ratings.overallRating.toFixed(1) }} <span>/ 5 · {{ ratings.ratingCount }} {{ t('ratings.count') }}</span></p>
      <div class="dims">
        <span class="wsp-chip">{{ t('ratings.reliability') }} {{ ratings.avgReliability.toFixed(1) }}</span>
        <span class="wsp-chip">{{ t('ratings.skillMatch') }} {{ ratings.avgSkillMatch.toFixed(1) }}</span>
        <span class="wsp-chip">{{ t('ratings.sportsmanship') }} {{ ratings.avgSportsmanship.toFixed(1) }}</span>
        <span class="wsp-chip">{{ t('ratings.communication') }} {{ ratings.avgCommunication.toFixed(1) }}</span>
      </div>
    </section>

    <section v-if="aboutText.trim()" class="wsp-panel about-preview">
      <h2>{{ t('profile.aboutTitle') }}</h2>
      <p>{{ aboutText }}</p>
    </section>

    <form class="wsp-panel form wsp-stack" @submit.prevent="save">
      <p v-if="isNewProfile" class="wsp-muted create-hint">{{ t('profile.createRequired') }}</p>
      <label class="wsp-label">{{ t('profile.displayName') }}
        <input v-model="displayName" class="wsp-input" required />
      </label>
      <label class="wsp-label">{{ t('profile.about') }}
        <textarea
          v-model="aboutText"
          class="wsp-textarea"
          rows="5"
          required
          minlength="20"
          maxlength="2000"
          :placeholder="t('profile.aboutPh')"
        />
        <span class="hint">{{ t('profile.aboutHint') }}</span>
      </label>
      <label class="wsp-label">{{ t('profile.preferredVenue') }}
        <input v-model="preferredVenue" class="wsp-input" :placeholder="t('profile.preferredVenuePh')" />
      </label>
      <div class="loc-grid">
        <label class="wsp-label">{{ t('profile.country') }}
          <SearchableSelect v-model="countryId" :options="countryOptions" show-clear />
        </label>
        <label v-if="cities.length" class="wsp-label">{{ t('profile.city') }}
          <SearchableSelect v-model="cityId" :options="cityOptions" show-clear />
        </label>
        <label v-if="districts.length" class="wsp-label">{{ t('profile.district') }}
          <SearchableSelect v-model="districtId" :options="districtOptions" show-clear />
        </label>
      </div>
      <div class="loc-grid">
        <label class="wsp-label">{{ t('profile.sport') }}
          <SearchableSelect v-model="sportId" :options="sportOptions" />
        </label>
        <label class="wsp-label">{{ t('profile.level') }}
          <SearchableSelect v-model="level" :options="levelOptions" />
        </label>
      </div>
      <label class="wsp-label">{{ t('profile.club') }}<input v-model="club" class="wsp-input" /></label>
      <label class="wsp-label">{{ t('profile.availability') }}<input v-model="availability" class="wsp-input" /></label>
      <button class="wsp-btn" type="submit">{{ t('profile.save') }}</button>
    </form>

    <section class="wsp-panel wsp-stack">
      <h2>{{ t('profile.presenceTitle') }}</h2>
      <p class="wsp-muted">{{ t('profile.presenceHint') }}</p>
      <ul class="av-list">
        <li v-for="a in availabilities" :key="a.id">
          <div>
            <strong>{{ locName(a.location) }}</strong>
            <span class="wsp-muted"> · {{ a.fromDate }} → {{ a.toDate }}</span>
            <p v-if="a.venueName" class="wsp-muted">{{ a.venueName }}</p>
          </div>
          <button type="button" class="wsp-btn danger" @click="removeAvailability(a.id)">{{ t('profile.remove') }}</button>
        </li>
      </ul>
      <div class="loc-grid">
        <label class="wsp-label">{{ t('profile.country') }}
          <SearchableSelect v-model="avCountryId" :options="avCountryOptions" show-clear />
        </label>
        <label v-if="avCities.length" class="wsp-label">{{ t('profile.city') }}
          <SearchableSelect v-model="avCityId" :options="avCityOptions" show-clear />
        </label>
        <label v-if="avDistricts.length" class="wsp-label">{{ t('profile.district') }}
          <SearchableSelect v-model="avDistrictId" :options="avDistrictOptions" show-clear />
        </label>
      </div>
      <div class="loc-grid">
        <label class="wsp-label">{{ t('profile.fromDate') }}
          <input v-model="avFrom" class="wsp-input" type="date" />
        </label>
        <label class="wsp-label">{{ t('profile.toDate') }}
          <input v-model="avTo" class="wsp-input" type="date" />
        </label>
        <label class="wsp-label">{{ t('profile.venueThere') }}
          <input v-model="avVenue" class="wsp-input" />
        </label>
      </div>
      <label class="wsp-label">{{ t('profile.note') }}
        <input v-model="avNote" class="wsp-input" />
      </label>
      <button type="button" class="wsp-btn" @click="addAvailability">{{ t('profile.addPresence') }}</button>
    </section>

    <p v-if="error" class="wsp-err">{{ error }}</p>
    <p v-if="message" class="wsp-ok">{{ message }}</p>
  </div>
</template>

<style scoped>
.banner {
  position: relative;
  min-height: clamp(140px, 20vw, 180px);
  overflow: hidden;
  border-radius: var(--wsp-radius);
  isolation: isolate;
  display: grid;
  align-items: end;
  box-shadow: var(--wsp-shadow-sm);
}
.banner-media {
  position: absolute; inset: 0; width: 100%; height: 100%;
  object-fit: cover; object-position: 60% 50%; z-index: 0;
}
.banner-veil {
  position: absolute; inset: 0; z-index: 1;
  background: linear-gradient(95deg, rgba(247,251,250,.95) 0%, rgba(247,251,250,.72) 48%, rgba(247,251,250,.22) 100%);
}
.banner-copy { position: relative; z-index: 2; padding: clamp(1.1rem, 2.6vw, 1.5rem); max-width: 38rem; }
h1 { margin: 0 0 .35rem; font-size: clamp(1.5rem, 3vw, 1.85rem); }
h2 { margin: 0 0 .4rem; font-size: 1.22rem; }
.banner-copy p { margin: 0; color: var(--wsp-muted); line-height: 1.55; }
.form { max-width: 760px; }
.create-hint { margin: 0; }
.hint { font-size: .82rem; color: var(--wsp-muted); font-weight: 400; }
.about-preview p {
  margin: .35rem 0 0;
  white-space: pre-wrap;
  line-height: 1.55;
  color: var(--wsp-ink);
}
.loc-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(180px, 1fr));
  gap: .9rem;
}
.ratings .overall { font-family: var(--font-display); font-size: 1.9rem; margin: .25rem 0 .7rem; }
.ratings .overall span { font-family: var(--font-body); font-size: .95rem; color: var(--wsp-muted); font-weight: 500; }
.dims { display: flex; flex-wrap: wrap; gap: .45rem; }
.av-list { list-style: none; padding: 0; margin: 0; display: grid; gap: .35rem; }
.av-list li {
  display: flex; justify-content: space-between; gap: .75rem; align-items: center; flex-wrap: wrap;
  padding: .75rem 0; border-bottom: 1px solid rgba(95,158,148,.12);
}
.av-list p { margin: .2rem 0 0; }
</style>
