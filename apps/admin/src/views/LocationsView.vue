<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'

const { t } = useI18n()
const countries = ref<any[]>([])
const children = ref<any[]>([])
const parentId = ref('')
const code = ref('')
const nameEn = ref('')
const nameTr = ref('')
const level = ref(1)

async function loadCountries() {
  countries.value = await api('/api/locations?level=0')
}

async function loadChildren() {
  children.value = parentId.value
    ? await api(`/api/locations?parentId=${parentId.value}`)
    : []
}

onMounted(loadCountries)

async function add() {
  await api('/api/locations', {
    method: 'POST',
    body: JSON.stringify({
      parentId: parentId.value || null,
      code: code.value,
      nameEn: nameEn.value,
      nameTr: nameTr.value,
      level: level.value,
    }),
  })
  code.value = ''
  nameEn.value = ''
  nameTr.value = ''
  await loadChildren()
}
</script>

<template>
  <div>
    <header class="adm-page-head">
      <h1>{{ t('locations.title') }}</h1>
      <p class="adm-muted">Europe seed: countries → cities → districts. Extend the tree here.</p>
    </header>
    <div class="adm-panel adm-stack">
      <label class="field">{{ t('locations.parent') }}
        <select v-model="parentId" class="adm-select" @change="loadChildren">
          <option value="">— countries —</option>
          <option v-for="c in countries" :key="c.id" :value="c.id">{{ c.nameEn }} / {{ c.nameTr }}</option>
        </select>
      </label>
      <ul class="tree">
        <li v-for="c in (parentId ? children : countries)" :key="c.id">
          <code>{{ c.code }}</code>
          <span>{{ c.nameEn }} / {{ c.nameTr }}</span>
          <span class="adm-chip">L{{ c.level }}</span>
        </li>
      </ul>
      <form class="adm-row" @submit.prevent="add">
        <input v-model="code" class="adm-input" :placeholder="t('locations.code')" required />
        <input v-model="nameEn" class="adm-input" :placeholder="t('locations.nameEn')" required />
        <input v-model="nameTr" class="adm-input" :placeholder="t('locations.nameTr')" required />
        <input v-model.number="level" class="adm-input level" type="number" min="1" max="2" />
        <button class="adm-btn" type="submit">{{ t('locations.add') }}</button>
      </form>
    </div>
  </div>
</template>

<style scoped>
.field { display: grid; gap: .35rem; max-width: 480px; color: var(--adm-muted); font-size: .9rem; font-weight: 500; }
.tree {
  list-style: none;
  padding: 0;
  margin: 0;
  max-height: 340px;
  overflow: auto;
  display: grid;
  gap: .35rem;
}
.tree li {
  display: flex;
  gap: .65rem;
  align-items: center;
  flex-wrap: wrap;
  padding: .55rem .65rem;
  border-radius: 10px;
  background: rgba(255,255,255,.55);
  border: 1px solid rgba(106,158,184,.12);
}
code {
  font-family: ui-monospace, SFMono-Regular, Menlo, monospace;
  font-size: .82rem;
  background: rgba(215,235,243,.55);
  padding: .12rem .4rem;
  border-radius: 6px;
}
.level { width: 4.5rem; }
</style>
