<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'

const { t, locale } = useI18n()
const title = ref('')
const body = ref('')
const href = ref('/requests')
const targetMode = ref<'user' | 'sport' | 'location'>('sport')
const userProfileId = ref('')
const sportId = ref('')
const countryId = ref('')
const cityId = ref('')
const users = ref<any[]>([])
const sports = ref<any[]>([])
const countries = ref<any[]>([])
const cities = ref<any[]>([])
const message = ref('')
const error = ref('')
const sending = ref(false)

const locName = (l: any) => (locale.value === 'tr' ? l.nameTr : l.nameEn)

onMounted(async () => {
  sports.value = await api('/api/sports')
  countries.value = await api('/api/locations?level=0')
  if (sports.value[0]) sportId.value = sports.value[0].id
  const userPage = await api<any>('/api/admin/users?page=1&pageSize=100')
  users.value = userPage.items || []
})

watch(countryId, async (id) => {
  cities.value = id ? await api(`/api/locations?parentId=${id}`) : []
  cityId.value = ''
})

async function send() {
  error.value = ''
  message.value = ''
  sending.value = true
  try {
    const payload: Record<string, unknown> = {
      title: title.value,
      body: body.value,
      href: href.value || null,
      userProfileId: null,
      sportId: null,
      locationId: null,
    }
    if (targetMode.value === 'user') payload.userProfileId = userProfileId.value || null
    if (targetMode.value === 'sport') payload.sportId = sportId.value || null
    if (targetMode.value === 'location') payload.locationId = cityId.value || countryId.value || null

    const res = await api<{ sent: number }>('/api/admin/notifications', {
      method: 'POST',
      body: JSON.stringify(payload),
    })
    message.value = t('notifications.sent', { count: res.sent })
    title.value = ''
    body.value = ''
  } catch (e: any) {
    error.value = e.message
  } finally {
    sending.value = false
  }
}
</script>

<template>
  <div class="page">
    <header class="head">
      <div>
        <h1>{{ t('notifications.title') }}</h1>
        <p>{{ t('notifications.sub') }}</p>
      </div>
    </header>

    <form class="panel stack" @submit.prevent="send">
      <label class="field">{{ t('notifications.msgTitle') }}
        <input v-model="title" required minlength="3" maxlength="200" />
      </label>
      <label class="field">{{ t('notifications.body') }}
        <textarea v-model="body" rows="4" required minlength="3" maxlength="2000" />
      </label>
      <label class="field">{{ t('notifications.href') }}
        <input v-model="href" placeholder="/requests" />
      </label>

      <fieldset class="target">
        <legend>{{ t('notifications.target') }}</legend>
        <div class="modes">
          <label><input v-model="targetMode" type="radio" value="user" /> {{ t('notifications.byUser') }}</label>
          <label><input v-model="targetMode" type="radio" value="sport" /> {{ t('notifications.bySport') }}</label>
          <label><input v-model="targetMode" type="radio" value="location" /> {{ t('notifications.byLocation') }}</label>
        </div>

        <label v-if="targetMode === 'user'" class="field">{{ t('nav.users') }}
          <select v-model="userProfileId" required>
            <option disabled value="">{{ t('notifications.pickUser') }}</option>
            <option v-for="u in users" :key="u.id" :value="u.id">{{ u.displayName }} · {{ u.email }}</option>
          </select>
        </label>

        <label v-if="targetMode === 'sport'" class="field">{{ t('nav.sports') }}
          <select v-model="sportId" required>
            <option v-for="s in sports" :key="s.id" :value="s.id">{{ s.name }}</option>
          </select>
        </label>

        <div v-if="targetMode === 'location'" class="grid2">
          <label class="field">{{ t('notifications.country') }}
            <select v-model="countryId" required>
              <option disabled value="">{{ t('notifications.pickCountry') }}</option>
              <option v-for="c in countries" :key="c.id" :value="c.id">{{ locName(c) }}</option>
            </select>
          </label>
          <label class="field">{{ t('notifications.city') }}
            <select v-model="cityId">
              <option value="">{{ t('notifications.allCities') }}</option>
              <option v-for="c in cities" :key="c.id" :value="c.id">{{ locName(c) }}</option>
            </select>
          </label>
        </div>
      </fieldset>

      <button class="adm-btn" type="submit" :disabled="sending">{{ t('notifications.send') }}</button>
      <p v-if="message" class="ok">{{ message }}</p>
      <p v-if="error" class="err">{{ error }}</p>
    </form>
  </div>
</template>

<style scoped>
.head { margin-bottom: 1rem; }
h1 { margin: 0 0 .35rem; font-family: var(--font-display); font-size: 1.7rem; }
.head p { margin: 0; color: var(--adm-muted); }
.panel {
  background: rgba(255,255,255,.78);
  border: 1px solid rgba(106,158,184,.16);
  border-radius: 14px;
  padding: 1rem 1.1rem;
  max-width: 720px;
}
.stack { display: grid; gap: .85rem; }
.field { display: grid; gap: .35rem; color: var(--adm-muted); font-size: .9rem; font-weight: 500; }
.field input, .field textarea, .field select, .target select {
  font: inherit;
  border: 1px solid rgba(106,119,136,.2);
  border-radius: 10px;
  padding: .55rem .7rem;
  background: #fff;
  color: var(--adm-ink);
}
.target {
  border: 1px solid rgba(106,158,184,.16);
  border-radius: 12px;
  padding: .75rem .85rem 1rem;
}
.modes { display: flex; flex-wrap: wrap; gap: .75rem 1rem; margin: .4rem 0 .85rem; }
.modes label { display: inline-flex; gap: .35rem; align-items: center; color: var(--adm-ink); font-weight: 500; }
.grid2 { display: grid; grid-template-columns: 1fr 1fr; gap: .75rem; }
.adm-btn {
  justify-self: start;
  border: 0;
  border-radius: 10px;
  padding: .65rem 1.1rem;
  background: linear-gradient(160deg, #7eb4c8, #4f879c);
  color: #fff;
  font-weight: 700;
  cursor: pointer;
}
.adm-btn:disabled { opacity: .55; cursor: not-allowed; }
.ok { color: #2f6b4f; margin: 0; }
.err { color: #b84d5c; margin: 0; }
@media (max-width: 640px) { .grid2 { grid-template-columns: 1fr; } }
</style>
