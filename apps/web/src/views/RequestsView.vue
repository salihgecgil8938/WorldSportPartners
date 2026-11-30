<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'

const { t } = useI18n()
const items = ref<any[]>([])
const error = ref('')

async function load() {
  try {
    items.value = await api('/api/partners/requests')
  } catch (e: any) {
    error.value = e.message
  }
}

onMounted(load)

async function respond(id: string, accept: boolean) {
  await api(`/api/partners/requests/${id}/respond`, {
    method: 'POST',
    body: JSON.stringify({ accept }),
  })
  await load()
}
</script>

<template>
  <div class="wsp-stack">
    <div>
      <h1>{{ t('requests.title') }}</h1>
      <p class="wsp-muted">{{ t('requests.sub') }}</p>
    </div>
    <p v-if="error" class="wsp-err">{{ error }}</p>
    <ul class="list">
      <li v-for="r in items" :key="r.id" class="wsp-panel row">
        <div>
          <strong>{{ r.direction === 'incoming' ? t('requests.incoming') : t('requests.outgoing') }}</strong>
          <p class="wsp-muted">{{ r.from.displayName }} → {{ r.to.displayName }} · {{ r.sport.name }} · {{ r.status }}</p>
        </div>
        <div v-if="r.direction === 'incoming' && r.status === 'Pending'" class="wsp-row">
          <button type="button" class="wsp-btn" @click="respond(r.id, true)">{{ t('requests.accept') }}</button>
          <button type="button" class="wsp-btn danger" @click="respond(r.id, false)">{{ t('requests.reject') }}</button>
        </div>
      </li>
    </ul>
  </div>
</template>

<style scoped>
h1 { margin: 0 0 .25rem; font-size: 1.7rem; }
.list { list-style: none; padding: 0; margin: 0; display: grid; gap: .75rem; }
.row { display: flex; justify-content: space-between; gap: 1rem; flex-wrap: wrap; align-items: center; }
.row p { margin: .3rem 0 0; }
</style>
