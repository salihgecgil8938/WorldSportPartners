<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'

const { t } = useI18n()
const sports = ref<any[]>([])
const code = ref('')
const name = ref('')

async function load() {
  sports.value = await api('/api/sports')
}

onMounted(load)

async function add() {
  await api('/api/sports', { method: 'POST', body: JSON.stringify({ code: code.value, name: name.value }) })
  code.value = ''
  name.value = ''
  await load()
}
</script>

<template>
  <div>
    <h1>{{ t('sports.title') }}</h1>
    <table>
      <thead><tr><th>{{ t('sports.code') }}</th><th>{{ t('sports.name') }}</th><th>{{ t('sports.active') }}</th></tr></thead>
      <tbody>
        <tr v-for="s in sports" :key="s.id"><td>{{ s.code }}</td><td>{{ s.name }}</td><td>{{ s.isActive }}</td></tr>
      </tbody>
    </table>
    <form class="row" @submit.prevent="add">
      <input v-model="code" :placeholder="t('sports.code')" required />
      <input v-model="name" :placeholder="t('sports.name')" required />
      <button type="submit">{{ t('sports.add') }}</button>
    </form>
  </div>
</template>

<style scoped>
table { width: 100%; border-collapse: collapse; margin-bottom: 1rem; }
th, td { text-align: left; padding: .5rem; border-bottom: 1px solid #334155; }
.row { display: flex; gap: .5rem; flex-wrap: wrap; }
input { padding: .5rem; border-radius: 8px; border: 1px solid #334155; background: #0f172a; color: #fff; }
button { background: #38bdf8; border: 0; padding: .5rem .8rem; border-radius: 8px; font-weight: 700; cursor: pointer; }
</style>
