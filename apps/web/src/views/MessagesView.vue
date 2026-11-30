<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '../api/client'

const { t } = useI18n()
const partnerships = ref<any[]>([])
const selected = ref('')
const messages = ref<any[]>([])
const body = ref('')
const myProfileId = ref('')
const error = ref('')

onMounted(async () => {
  try {
    const me = await api<any>('/api/profiles/me')
    myProfileId.value = me.id
  } catch { /* */ }
  const reqs = await api<any[]>('/api/partners/requests')
  partnerships.value = reqs.filter((r) => r.status === 'Accepted' || r.status === 1)
})

watch(selected, async (id) => {
  if (!id) return
  messages.value = await api(`/api/messages?partnerRequestId=${id}`)
})

async function send() {
  error.value = ''
  try {
    await api('/api/messages', {
      method: 'POST',
      body: JSON.stringify({ partnerRequestId: selected.value, body: body.value }),
    })
    body.value = ''
    messages.value = await api(`/api/messages?partnerRequestId=${selected.value}`)
  } catch (e: any) {
    error.value = e.message
  }
}

const label = (r: any) => {
  const other = r.from.id === myProfileId.value ? r.to.displayName : r.from.displayName
  return `${other} (${r.sport.name})`
}
</script>

<template>
  <div>
    <h1>{{ t('messages.title') }}</h1>
    <select v-model="selected">
      <option value="">{{ t('messages.pick') }}</option>
      <option v-for="p in partnerships" :key="p.id" :value="p.id">{{ label(p) }}</option>
    </select>
    <div v-if="selected" class="thread">
      <div v-for="m in messages" :key="m.id" class="bubble" :class="{ mine: m.senderProfileId === myProfileId }">
        {{ m.body }}
        <small>{{ new Date(m.sentAt).toLocaleString() }}</small>
      </div>
      <form class="composer" @submit.prevent="send">
        <input v-model="body" :placeholder="t('messages.placeholder')" required />
        <button type="submit">{{ t('messages.send') }}</button>
      </form>
    </div>
    <p v-if="error" class="err">{{ error }}</p>
  </div>
</template>

<style scoped>
select { width: 100%; max-width: 420px; padding: .55rem; border-radius: 8px; background: #0b1f1d; color: #fff; border: 1px solid rgba(255,255,255,.15); margin-bottom: 1rem; }
.thread { display: grid; gap: .5rem; }
.bubble { background: rgba(255,255,255,.06); padding: .7rem .9rem; border-radius: 10px; max-width: 80%; display: grid; gap: .2rem; }
.bubble.mine { justify-self: end; background: rgba(20,184,166,.25); }
.bubble small { opacity: .6; font-size: .75rem; }
.composer { display: flex; gap: .5rem; margin-top: .5rem; }
.composer input { flex: 1; padding: .55rem; border-radius: 8px; border: 1px solid rgba(255,255,255,.15); background: #0b1f1d; color: #fff; }
button { background: #14b8a6; color: #042f2e; border: 0; border-radius: 8px; padding: .55rem .9rem; font-weight: 700; cursor: pointer; }
.err { color: #fca5a5; }
</style>
