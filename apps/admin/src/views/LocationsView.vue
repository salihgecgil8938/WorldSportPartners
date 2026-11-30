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
    <label>{{ t('locations.parent') }}
      <select v-model="parentId" @change="loadChildren">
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
      <input v-model="code" :placeholder="t('locations.code')" required />
      <input v-model="nameEn" :placeholder="t('locations.nameEn')" required />
      <input v-model="nameTr" :placeholder="t('locations.nameTr')" required />
      <input v-model.number="level" type="number" min="1" max="3" />
      <button type="submit">{{ t('locations.add') }}</button>
    </form>
  </div>
</template>

<style scoped>
label { display: grid; gap: .35rem; margin-bottom: 1rem; max-width: 420px; }
select, input { padding: .5rem; border-radius: 8px; border: 1px solid #334155; background: #0f172a; color: #fff; }
.row { display: flex; gap: .5rem; flex-wrap: wrap; }
button { background: #38bdf8; border: 0; padding: .5rem .8rem; border-radius: 8px; font-weight: 700; cursor: pointer; }
ul { padding-left: 1.1rem; max-height: 280px; overflow: auto; }
</style>
