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
    <header class="adm-page-head">
      <h1>{{ t('sports.title') }}</h1>
      <p class="adm-muted">Catalog of sports available to athletes.</p>
    </header>
    <div class="adm-panel adm-stack">
      <table class="adm-table">
        <thead>
          <tr>
            <th>{{ t('sports.code') }}</th>
            <th>{{ t('sports.name') }}</th>
            <th>{{ t('sports.active') }}</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="s in sports" :key="s.id">
            <td><code>{{ s.code }}</code></td>
            <td>{{ s.name }}</td>
            <td>
              <span class="adm-chip" :class="{ off: !s.isActive }">{{ s.isActive ? 'ON' : 'OFF' }}</span>
            </td>
          </tr>
        </tbody>
      </table>
      <form class="adm-row" @submit.prevent="add">
        <input v-model="code" class="adm-input" :placeholder="t('sports.code')" required />
        <input v-model="name" class="adm-input grow" :placeholder="t('sports.name')" required />
        <button class="adm-btn" type="submit">{{ t('sports.add') }}</button>
      </form>
    </div>
  </div>
</template>

<style scoped>
code {
  font-family: ui-monospace, SFMono-Regular, Menlo, monospace;
  font-size: .86rem;
  background: rgba(215,235,243,.55);
  padding: .15rem .4rem;
  border-radius: 6px;
}
.grow { flex: 1 1 180px; }
</style>
