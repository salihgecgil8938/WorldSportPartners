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
  <div class="wsp-stack">
    <div>
      <h1>{{ t('messages.title') }}</h1>
      <p class="wsp-muted">{{ t('messages.sub') }}</p>
    </div>
    <select v-model="selected" class="wsp-select pick">
      <option value="">{{ t('messages.pick') }}</option>
      <option v-for="p in partnerships" :key="p.id" :value="p.id">{{ label(p) }}</option>
    </select>
    <div v-if="selected" class="wsp-panel thread">
      <div
        v-for="m in messages"
        :key="m.id"
        class="bubble"
        :class="{ mine: m.senderProfileId === myProfileId }"
      >
        {{ m.body }}
        <small>{{ new Date(m.sentAt).toLocaleString() }}</small>
      </div>
      <form class="composer" @submit.prevent="send">
        <input v-model="body" class="wsp-input" :placeholder="t('messages.placeholder')" required />
        <button class="wsp-btn" type="submit">{{ t('messages.send') }}</button>
      </form>
    </div>
    <p v-if="error" class="wsp-err">{{ error }}</p>
  </div>
</template>

<style scoped>
h1 { margin: 0 0 .25rem; font-size: 1.7rem; }
.pick { max-width: 420px; }
.thread { display: grid; gap: .55rem; min-height: 240px; }
.bubble {
  background: rgba(255,255,255,.75);
  border: 1px solid rgba(95,158,148,.14);
  padding: .75rem .95rem;
  border-radius: 14px;
  max-width: min(80%, 34rem);
  display: grid;
  gap: .2rem;
}
.bubble.mine {
  justify-self: end;
  background: rgba(216,239,233,.85);
  border: 1px solid rgba(95,158,148,.22);
}
.bubble small { opacity: .6; font-size: .75rem; }
.composer { display: flex; gap: .5rem; margin-top: .35rem; }
.composer .wsp-input { flex: 1; }
</style>
