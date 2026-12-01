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
  return `${other} · ${r.sport.name}`
}
</script>

<template>
  <div class="page wsp-stack wsp-rise">
    <header class="wsp-page-head">
      <h1>{{ t('messages.title') }}</h1>
      <p>{{ t('messages.sub') }}</p>
    </header>
    <select v-model="selected" class="wsp-select pick">
      <option value="">{{ t('messages.pick') }}</option>
      <option v-for="p in partnerships" :key="p.id" :value="p.id">{{ label(p) }}</option>
    </select>
    <div v-if="selected" class="wsp-panel thread">
      <div class="stream">
        <div
          v-for="m in messages"
          :key="m.id"
          class="bubble"
          :class="{ mine: m.senderProfileId === myProfileId }"
        >
          <span>{{ m.body }}</span>
          <small>{{ new Date(m.sentAt).toLocaleString() }}</small>
        </div>
        <p v-if="!messages.length" class="wsp-muted empty-msg">{{ t('messages.placeholder') }}</p>
      </div>
      <form class="composer" @submit.prevent="send">
        <input v-model="body" class="wsp-input" :placeholder="t('messages.placeholder')" required />
        <button class="wsp-btn" type="submit">{{ t('messages.send') }}</button>
      </form>
    </div>
    <p v-else class="wsp-empty">{{ t('messages.pick') }}</p>
    <p v-if="error" class="wsp-err">{{ error }}</p>
  </div>
</template>

<style scoped>
.pick { max-width: 440px; }
.thread {
  display: grid;
  gap: .85rem;
  min-height: 320px;
  grid-template-rows: 1fr auto;
}
.stream {
  display: grid;
  gap: .55rem;
  align-content: start;
  max-height: 420px;
  overflow: auto;
  padding-right: .2rem;
}
.bubble {
  background: rgba(255,255,255,.8);
  border: 1px solid rgba(95,158,148,.14);
  padding: .8rem 1rem;
  border-radius: 14px 14px 14px 6px;
  max-width: min(82%, 36rem);
  display: grid;
  gap: .25rem;
  box-shadow: var(--wsp-shadow-sm);
}
.bubble.mine {
  justify-self: end;
  background: linear-gradient(160deg, rgba(215,239,232,.95), rgba(255,255,255,.75));
  border: 1px solid rgba(95,158,148,.22);
  border-radius: 14px 14px 6px 14px;
}
.bubble small { opacity: .58; font-size: .74rem; }
.empty-msg { margin: 1rem 0; text-align: center; }
.composer {
  display: flex;
  gap: .55rem;
  padding-top: .35rem;
  border-top: 1px solid rgba(95,158,148,.12);
}
.composer .wsp-input { flex: 1; }
@media (max-width: 520px) {
  .composer { flex-direction: column; }
  .composer .wsp-btn { width: 100%; }
}
</style>
