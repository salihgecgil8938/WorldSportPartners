<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'

const { t, locale } = useI18n()
const displayName = ref('')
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
const message = ref('')
const error = ref('')

const locName = (l: any) => (locale.value === 'tr' ? l.nameTr : l.nameEn)

onMounted(async () => {
  sports.value = await api('/api/sports')
  countries.value = await api('/api/locations?level=0')
  if (sports.value.length) sportId.value = sports.value[0].id
  try {
    const me = await api<any>('/api/profiles/me')
    displayName.value = me.displayName || ''
    if (me.sportProfiles?.[0]) {
      const sp = me.sportProfiles[0]
      sportId.value = sp.sportId
      level.value = sp.level || 'intermediate'
      club.value = sp.club || ''
      availability.value = sp.availability || ''
    }
    if (me.location) {
      await hydrateLocation(me.location)
    }
  } catch {
    /* new user */
  }
})

async function hydrateLocation(loc: any) {
  if (loc.level === 0) {
    countryId.value = loc.id
    cities.value = await api(`/api/locations?parentId=${loc.id}`)
  } else if (loc.level === 1) {
    cityId.value = loc.id
    const parent = loc.parentId
    if (parent) {
      countryId.value = parent
      cities.value = await api(`/api/locations?parentId=${parent}`)
      districts.value = await api(`/api/locations?parentId=${loc.id}`)
    }
  } else if (loc.level === 2) {
    districtId.value = loc.id
    // need parents: fetch all and walk — locations list by id not available; use parent chain via queries
    // me.location only has direct fields; reload parents from search of cities
    const allCountries = countries.value
    for (const c of allCountries) {
      const cs = await api<any[]>(`/api/locations?parentId=${c.id}`)
      for (const city of cs) {
        const ds = await api<any[]>(`/api/locations?parentId=${city.id}`)
        if (ds.some((d) => d.id === loc.id)) {
          countryId.value = c.id
          cities.value = cs
          cityId.value = city.id
          districts.value = ds
          return
        }
      }
    }
  }
}

watch(countryId, async (id) => {
  cities.value = id ? await api(`/api/locations?parentId=${id}`) : []
  cityId.value = ''
  districts.value = []
  districtId.value = ''
})

watch(cityId, async (id) => {
  districts.value = id ? await api(`/api/locations?parentId=${id}`) : []
  districtId.value = ''
})

async function save() {
  error.value = ''
  message.value = ''
  try {
    await api('/api/profiles/me', {
      method: 'PUT',
      body: JSON.stringify({
        displayName: displayName.value,
        locationId: districtId.value || cityId.value || countryId.value || null,
        sportId: sportId.value,
        level: level.value,
        club: club.value,
        availability: availability.value,
      }),
    })
    message.value = t('profile.saved')
  } catch (e: any) {
    error.value = e.message
  }
}
</script>

<template>
  <form class="wsp-panel wsp-stack" @submit.prevent="save">
    <div>
      <h1>{{ t('profile.title') }}</h1>
      <p class="wsp-muted">{{ t('profile.hint') }}</p>
    </div>
    <label class="wsp-label">{{ t('profile.displayName') }}
      <input v-model="displayName" class="wsp-input" required />
    </label>
    <label class="wsp-label">{{ t('profile.country') }}
      <select v-model="countryId" class="wsp-select">
        <option value="">—</option>
        <option v-for="c in countries" :key="c.id" :value="c.id">{{ locName(c) }}</option>
      </select>
    </label>
    <label v-if="cities.length" class="wsp-label">{{ t('profile.city') }}
      <select v-model="cityId" class="wsp-select">
        <option value="">—</option>
        <option v-for="c in cities" :key="c.id" :value="c.id">{{ locName(c) }}</option>
      </select>
    </label>
    <label v-if="districts.length" class="wsp-label">{{ t('profile.district') }}
      <select v-model="districtId" class="wsp-select">
        <option value="">—</option>
        <option v-for="d in districts" :key="d.id" :value="d.id">{{ locName(d) }}</option>
      </select>
    </label>
    <label class="wsp-label">{{ t('profile.sport') }}
      <select v-model="sportId" class="wsp-select">
        <option v-for="s in sports" :key="s.id" :value="s.id">{{ s.name }}</option>
      </select>
    </label>
    <label class="wsp-label">{{ t('profile.level') }}
      <select v-model="level" class="wsp-select">
        <option value="beginner">{{ t('levels.beginner') }}</option>
        <option value="intermediate">{{ t('levels.intermediate') }}</option>
        <option value="advanced">{{ t('levels.advanced') }}</option>
      </select>
    </label>
    <label class="wsp-label">{{ t('profile.club') }}<input v-model="club" class="wsp-input" /></label>
    <label class="wsp-label">{{ t('profile.availability') }}<input v-model="availability" class="wsp-input" /></label>
    <p v-if="error" class="wsp-err">{{ error }}</p>
    <p v-if="message" class="wsp-ok">{{ message }}</p>
    <button class="wsp-btn" type="submit">{{ t('profile.save') }}</button>
  </form>
</template>

<style scoped>
h1 { margin: 0 0 .25rem; font-size: 1.7rem; }
</style>
