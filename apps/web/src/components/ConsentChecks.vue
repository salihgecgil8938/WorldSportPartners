<script setup lang="ts">
import { useI18n } from 'vue-i18n'

defineProps<{
  privacy: boolean
  messaging: boolean
}>()

const emit = defineEmits<{
  'update:privacy': [value: boolean]
  'update:messaging': [value: boolean]
}>()

const { t } = useI18n()
</script>

<template>
  <div class="consent wsp-stack">
    <p class="lead">{{ t('consent.lead') }}</p>

    <div class="block">
      <h3>{{ t('consent.privacyTitle') }}</h3>
      <p>{{ t('consent.privacyBody') }}</p>
      <label class="check">
        <input
          type="checkbox"
          :checked="privacy"
          required
          @change="emit('update:privacy', ($event.target as HTMLInputElement).checked)"
        />
        <span>{{ t('consent.privacyAccept') }}</span>
      </label>
    </div>

    <div class="block">
      <h3>{{ t('consent.messagingTitle') }}</h3>
      <p>{{ t('consent.messagingBody') }}</p>
      <label class="check">
        <input
          type="checkbox"
          :checked="messaging"
          required
          @change="emit('update:messaging', ($event.target as HTMLInputElement).checked)"
        />
        <span>{{ t('consent.messagingAccept') }}</span>
      </label>
    </div>
  </div>
</template>

<style scoped>
.consent { gap: .85rem; }
.lead { margin: 0; color: var(--wsp-muted); font-size: .9rem; line-height: 1.45; }
.block {
  display: grid;
  gap: .55rem;
  border: 1px solid rgba(95,158,148,.18);
  border-radius: 12px;
  padding: .85rem .95rem;
  background: rgba(255,255,255,.72);
}
.block h3 {
  margin: 0;
  font-size: .98rem;
  font-weight: 650;
}
.block p {
  margin: 0;
  color: var(--wsp-muted);
  font-size: .88rem;
  line-height: 1.5;
}
.check {
  display: flex;
  gap: .65rem;
  align-items: flex-start;
  font-size: .92rem;
  line-height: 1.4;
  cursor: pointer;
}
.check input {
  margin-top: .2rem;
  width: 1.05rem;
  height: 1.05rem;
  accent-color: var(--wsp-accent-strong);
  flex-shrink: 0;
}
</style>
