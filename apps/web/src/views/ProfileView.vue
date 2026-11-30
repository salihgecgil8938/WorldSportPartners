<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'

const { t, locale } = useI18n()
const displayName = ref('')
const countryId = ref<string>('')
const locationId = ref<string>('')
const sportId = ref<string>('')
const level = ref('intermediate')
const club = ref('')
const availability = ref('')
const countries = ref<any[]>([])
const cities = ref<any[]>([])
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
    if (me.locationId) {
      locationId.value = me.locationId
      // find country for sub-location
    }
    if (me.sportProfiles?.[0]) {
      const sp = me.sportProfiles[0]
      sportId.value = sp.sportId
      level.value = sp.level || 'intermediate'
      club.value = sp.club || ''
      availability.value = sp.availability || ''
    }
  } catch {
    /* new user */
  }
})

watch(countryId, async (id) => {
  cities.value = id ? await api(`/api/locations?parentId=${id}`) : []
  locationId.value = ''
})

async function save() {
  error.value = ''
  message.value = ''
  try {
    await api('/api/profiles/me', {
      method: 'PUT',
      body: JSON.stringify({
        displayName: displayName.value,
        locationId: locationId.value || countryId.value || null,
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
  <form class="card" @submit.prevent="save">
    <h1>{{ t('profile.title') }}</h1>
    <label>{{ t('profile.displayName') }}<input v-model="displayName" required /></label>
    <label>{{ t('profile.country') }}
      <select v-model="countryId">
        <option value="">—</option>
        <option v-for="c in countries" :key="c.id" :value="c.id">{{ locName(c) }}</option>
      </select>
    </label>
    <label v-if="cities.length">{{ t('profile.subLocation') }}
      <select v-model="locationId">
        <option value="">—</option>
        <option v-for="c in cities" :key="c.id" :value="c.id">{{ locName(c) }}</option>
      </select>
    </label>
    <label>{{ t('profile.sport') }}
      <select v-model="sportId">
        <option v-for="s in sports" :key="s.id" :value="s.id">{{ s.name }}</option>
      </select>
    </label>
    <label>{{ t('profile.level') }}
      <select v-model="level">
        <option value="beginner">{{ t('levels.beginner') }}</option>
        <option value="intermediate">{{ t('levels.intermediate') }}</option>
        <option value="advanced">{{ t('levels.advanced') }}</option>
      </select>
    </label>
    <label>{{ t('profile.club') }}<input v-model="club" /></label>
    <label>{{ t('profile.availability') }}<input v-model="availability" /></label>
    <p v-if="error" class="err">{{ error }}</p>
    <p v-if="message" class="ok">{{ message }}</p>
    <button type="submit">{{ t('profile.save') }}</button>
  </form>
</template>

<style scoped>
.card { background: rgba(255,255,255,.04); border: 1px solid rgba(255,255,255,.08); border-radius: 12px; padding: 1.5rem; display: grid; gap: .75rem; }
label { display: grid; gap: .3rem; font-size: .9rem; }
input, select { padding: .55rem .7rem; border-radius: 8px; border: 1px solid rgba(255,255,255,.15); background: #0b1f1d; color: #fff; }
button { background: #14b8a6; color: #042f2e; border: 0; border-radius: 8px; padding: .65rem; font-weight: 700; cursor: pointer; }
.err { color: #fca5a5; } .ok { color: #6ee7b7; }
</style>
