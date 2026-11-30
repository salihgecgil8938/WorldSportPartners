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
  <div>
    <h1>{{ t('requests.title') }}</h1>
    <p v-if="error" class="err">{{ error }}</p>
    <ul class="list">
      <li v-for="r in items" :key="r.id">
        <div>
          <strong>{{ r.direction === 'incoming' ? t('requests.incoming') : t('requests.outgoing') }}</strong>
          — {{ r.from.displayName }} → {{ r.to.displayName }} ({{ r.sport.name }})
          <em>{{ r.status }}</em>
        </div>
        <div v-if="r.direction === 'incoming' && r.status === 'Pending'" class="actions">
          <button type="button" @click="respond(r.id, true)">{{ t('requests.accept') }}</button>
          <button type="button" class="ghost" @click="respond(r.id, false)">{{ t('requests.reject') }}</button>
        </div>
      </li>
    </ul>
  </div>
</template>

<style scoped>
.list { list-style: none; padding: 0; display: grid; gap: .75rem; }
.list li { background: rgba(255,255,255,.04); padding: 1rem; border-radius: 10px; display: flex; justify-content: space-between; gap: 1rem; flex-wrap: wrap; }
button { background: #14b8a6; color: #042f2e; border: 0; border-radius: 8px; padding: .4rem .7rem; font-weight: 700; cursor: pointer; }
.ghost { background: transparent; color: #fca5a5; border: 1px solid #fca5a5; }
.err { color: #fca5a5; }
</style>
