<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'

const { t } = useI18n()
const users = ref<any[]>([])

async function load() {
  users.value = await api('/api/admin/users')
}

onMounted(load)

async function toggle(u: any) {
  await api(`/api/admin/users/${u.id}/active`, {
    method: 'POST',
    body: JSON.stringify({ isActive: !u.isActive }),
  })
  await load()
}
</script>

<template>
  <div>
    <h1>{{ t('users.title') }}</h1>
    <div class="adm-panel">
      <table>
        <thead>
          <tr>
            <th>{{ t('users.name') }}</th>
            <th>{{ t('users.email') }}</th>
            <th>{{ t('users.active') }}</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="u in users" :key="u.id">
            <td>{{ u.displayName }}</td>
            <td>{{ u.email }}</td>
            <td>{{ u.isActive }}</td>
            <td><button class="adm-btn" type="button" @click="toggle(u)">{{ t('users.toggle') }}</button></td>
          </tr>
        </tbody>
      </table>
    </div>
  </div>
</template>

<style scoped>
h1 { margin: 0 0 1rem; }
table { width: 100%; border-collapse: collapse; }
th, td { text-align: left; padding: .55rem; border-bottom: 1px solid rgba(106,158,184,.18); }
</style>
