<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'

const { t, locale } = useI18n()
const sports = ref<any[]>([])
const countries = ref<any[]>([])
const cities = ref<any[]>([])
const sportId = ref('')
const countryId = ref('')
const locationId = ref('')
const level = ref('')
const results = ref<any[]>([])
const error = ref('')
const note = ref('')

const locName = (l: any) => l ? (locale.value === 'tr' ? l.nameTr : l.nameEn) : ''

onMounted(async () => {
  sports.value = await api('/api/sports')
  countries.value = await api('/api/locations?level=0')
  if (sports.value[0]) sportId.value = sports.value[0].id
})

async function onCountry() {
  cities.value = countryId.value ? await api(`/api/locations?parentId=${countryId.value}`) : []
  locationId.value = countryId.value
}

async function run() {
  error.value = ''
  note.value = ''
  const params = new URLSearchParams({ sportId: sportId.value })
  if (locationId.value) params.set('locationId', locationId.value)
  if (level.value) params.set('level', level.value)
  try {
    results.value = await api(`/api/partners/search?${params}`)
    if (!results.value.length) note.value = t('search.empty')
  } catch (e: any) {
    error.value = e.message
  }
}

async function request(toUserProfileId: string) {
  try {
    await api('/api/partners/requests', {
      method: 'POST',
      body: JSON.stringify({ toUserProfileId, sportId: sportId.value, message: '' }),
    })
    note.value = t('search.requestSent')
  } catch (e: any) {
    error.value = e.message
  }
}
</script>

<template>
  <div class="page wsp-stack">
    <header class="banner">
      <img class="banner-media" src="/images/atmosphere-paddle.jpg" alt="" width="1200" height="900" loading="lazy" />
      <div class="banner-veil" aria-hidden="true" />
      <div class="banner-copy">
        <h1>{{ t('search.title') }}</h1>
        <p>{{ t('search.sub') }}</p>
      </div>
    </header>
    <div class="wsp-panel filters wsp-row">
      <select v-model="sportId" class="wsp-select grow">
        <option v-for="s in sports" :key="s.id" :value="s.id">{{ s.name }}</option>
      </select>
      <select v-model="countryId" class="wsp-select grow" @change="onCountry">
        <option value="">{{ t('profile.country') }}</option>
        <option v-for="c in countries" :key="c.id" :value="c.id">{{ locName(c) }}</option>
      </select>
      <select v-model="locationId" class="wsp-select grow">
        <option :value="countryId || ''">{{ t('profile.city') }}</option>
        <option v-for="c in cities" :key="c.id" :value="c.id">{{ locName(c) }}</option>
      </select>
      <select v-model="level" class="wsp-select">
        <option value="">{{ t('profile.level') }}</option>
        <option value="beginner">{{ t('levels.beginner') }}</option>
        <option value="intermediate">{{ t('levels.intermediate') }}</option>
        <option value="advanced">{{ t('levels.advanced') }}</option>
      </select>
      <button type="button" class="wsp-btn" @click="run">{{ t('search.run') }}</button>
    </div>
    <p v-if="error" class="wsp-err">{{ error }}</p>
    <p v-if="note" class="wsp-ok">{{ note }}</p>
    <ul class="list">
      <li v-for="r in results" :key="r.profileId" class="wsp-panel card">
        <div>
          <strong>{{ r.displayName }}</strong>
          <p class="wsp-muted">{{ locName(r.location) }} · {{ r.level }} · {{ r.club }}</p>
        </div>
        <button type="button" class="wsp-btn" @click="request(r.profileId)">{{ t('search.request') }}</button>
      </li>
    </ul>
  </div>
</template>

<style scoped>
.banner {
  position: relative;
  min-height: 168px;
  overflow: hidden;
  border-radius: 20px;
  isolation: isolate;
  display: grid;
  align-items: end;
}
.banner-media {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
  object-fit: cover;
  object-position: center 55%;
  z-index: 0;
}
.banner-veil {
  position: absolute;
  inset: 0;
  z-index: 1;
  background: linear-gradient(90deg, rgba(247,251,250,.92) 0%, rgba(247,251,250,.55) 55%, rgba(247,251,250,.2) 100%);
}
.banner-copy {
  position: relative;
  z-index: 2;
  padding: 1.35rem 1.4rem;
}
h1 { margin: 0 0 .25rem; font-size: 1.7rem; }
.banner-copy p { margin: 0; color: var(--wsp-muted); }
.filters .grow { flex: 1 1 160px; min-width: 140px; }
.list { list-style: none; padding: 0; margin: 0; display: grid; gap: .75rem; }
.card { display: flex; justify-content: space-between; gap: 1rem; align-items: center; flex-wrap: wrap; }
.card p { margin: .25rem 0 0; }
</style>
