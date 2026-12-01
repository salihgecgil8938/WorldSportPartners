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
    <header class="adm-page-head">
      <h1>{{ t('users.title') }}</h1>
      <p class="adm-muted">Activate or suspend athlete profiles.</p>
    </header>
    <div class="adm-panel">
      <table class="adm-table">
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
            <td><strong>{{ u.displayName }}</strong></td>
            <td class="adm-muted">{{ u.email }}</td>
            <td>
              <span class="adm-chip" :class="{ off: !u.isActive }">{{ u.isActive ? 'ON' : 'OFF' }}</span>
            </td>
            <td>
              <button class="adm-btn ghost" type="button" @click="toggle(u)">{{ t('users.toggle') }}</button>
            </td>
          </tr>
        </tbody>
      </table>
    </div>
  </div>
</template>
