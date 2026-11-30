<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'

const { t, locale } = useI18n()
const sports = ref<any[]>([])
const countries = ref<any[]>([])
const sportId = ref('')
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
    note.value = 'OK'
  } catch (e: any) {
    error.value = e.message
  }
}
</script>

<template>
  <div>
    <h1>{{ t('search.title') }}</h1>
    <div class="filters">
      <select v-model="sportId"><option v-for="s in sports" :key="s.id" :value="s.id">{{ s.name }}</option></select>
      <select v-model="locationId">
        <option value="">{{ t('profile.country') }}</option>
        <option v-for="c in countries" :key="c.id" :value="c.id">{{ locName(c) }}</option>
      </select>
      <select v-model="level">
        <option value="">{{ t('profile.level') }}</option>
        <option value="beginner">{{ t('levels.beginner') }}</option>
        <option value="intermediate">{{ t('levels.intermediate') }}</option>
        <option value="advanced">{{ t('levels.advanced') }}</option>
      </select>
      <button type="button" @click="run">{{ t('search.run') }}</button>
    </div>
    <p v-if="error" class="err">{{ error }}</p>
    <p v-if="note">{{ note }}</p>
    <ul class="list">
      <li v-for="r in results" :key="r.profileId">
        <strong>{{ r.displayName }}</strong>
        <span>{{ locName(r.location) }} · {{ r.level }} · {{ r.club }}</span>
        <button type="button" @click="request(r.profileId)">{{ t('search.request') }}</button>
      </li>
    </ul>
  </div>
</template>

<style scoped>
.filters { display: flex; flex-wrap: wrap; gap: .5rem; margin-bottom: 1rem; }
select, button { padding: .5rem .7rem; border-radius: 8px; border: 1px solid rgba(255,255,255,.15); background: #0b1f1d; color: #fff; }
button { background: #14b8a6; color: #042f2e; border: 0; font-weight: 700; cursor: pointer; }
.list { list-style: none; padding: 0; display: grid; gap: .75rem; }
.list li { display: grid; gap: .25rem; background: rgba(255,255,255,.04); padding: 1rem; border-radius: 10px; }
.err { color: #fca5a5; }
</style>
