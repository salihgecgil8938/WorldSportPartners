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
  <div class="wrap">
    <h1>{{ t('sports.title') }}</h1>
    <div class="adm-panel">
      <table>
        <thead><tr><th>{{ t('sports.code') }}</th><th>{{ t('sports.name') }}</th><th>{{ t('sports.active') }}</th></tr></thead>
        <tbody>
          <tr v-for="s in sports" :key="s.id"><td>{{ s.code }}</td><td>{{ s.name }}</td><td>{{ s.isActive }}</td></tr>
        </tbody>
      </table>
      <form class="row" @submit.prevent="add">
        <input v-model="code" class="adm-input" :placeholder="t('sports.code')" required />
        <input v-model="name" class="adm-input" :placeholder="t('sports.name')" required />
        <button class="adm-btn" type="submit">{{ t('sports.add') }}</button>
      </form>
    </div>
  </div>
</template>

<style scoped>
h1 { margin: 0 0 1rem; }
table { width: 100%; border-collapse: collapse; margin-bottom: 1rem; }
th, td { text-align: left; padding: .55rem; border-bottom: 1px solid rgba(106,158,184,.18); }
.row { display: flex; gap: .5rem; flex-wrap: wrap; }
</style>
