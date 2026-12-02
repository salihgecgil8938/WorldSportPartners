<script setup lang="ts">
defineProps<{
  page: number
  totalPages: number
  total: number
}>()
const emit = defineEmits<{ (e: 'update:page', value: number): void }>()
</script>

<template>
  <div class="pager" v-if="totalPages > 0">
    <button type="button" class="adm-btn ghost" :disabled="page <= 1" @click="emit('update:page', page - 1)">‹</button>
    <span>{{ page }} / {{ totalPages || 1 }} · {{ total }}</span>
    <button type="button" class="adm-btn ghost" :disabled="page >= totalPages" @click="emit('update:page', page + 1)">›</button>
  </div>
</template>

<style scoped>
.pager {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  gap: .55rem;
  flex-wrap: wrap;
  color: var(--adm-muted);
  font-size: .9rem;
  font-weight: 500;
}
.pager .adm-btn { min-width: 2.4rem; padding: .4rem .65rem; }
.pager .adm-btn:disabled { opacity: .4; cursor: not-allowed; transform: none; }
</style>
