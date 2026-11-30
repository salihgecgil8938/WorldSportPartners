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
    <h1>{{ t('locations.title') }}</h1>
    <p class="adm-muted">Europe seed: countries → cities → districts. Add more via form.</p>
    <div class="adm-panel stack">
      <label>{{ t('locations.parent') }}
        <select v-model="parentId" class="adm-select" @change="loadChildren">
          <option value="">— countries —</option>
          <option v-for="c in countries" :key="c.id" :value="c.id">{{ c.nameEn }} / {{ c.nameTr }}</option>
        </select>
      </label>
      <ul>
        <li v-for="c in (parentId ? children : countries)" :key="c.id">
          {{ c.code }} — {{ c.nameEn }} / {{ c.nameTr }} (L{{ c.level }})
        </li>
      </ul>
      <form class="row" @submit.prevent="add">
        <input v-model="code" class="adm-input" :placeholder="t('locations.code')" required />
        <input v-model="nameEn" class="adm-input" :placeholder="t('locations.nameEn')" required />
        <input v-model="nameTr" class="adm-input" :placeholder="t('locations.nameTr')" required />
        <input v-model.number="level" class="adm-input" type="number" min="1" max="2" />
        <button class="adm-btn" type="submit">{{ t('locations.add') }}</button>
      </form>
    </div>
  </div>
</template>

<style scoped>
h1 { margin: 0 0 .35rem; }
.stack { display: grid; gap: .85rem; }
label { display: grid; gap: .35rem; max-width: 480px; color: var(--adm-muted); }
.row { display: flex; gap: .5rem; flex-wrap: wrap; }
ul { padding-left: 1.1rem; max-height: 320px; overflow: auto; margin: 0; }
</style>
