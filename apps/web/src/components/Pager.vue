<script setup lang="ts">
import { computed } from 'vue'
import SearchableSelect from './SearchableSelect.vue'

const props = defineProps<{
  page: number
  pageSize: number
  totalPages: number
  total: number
}>()
const emit = defineEmits<{
  (e: 'update:page', value: number): void
  (e: 'update:pageSize', value: number): void
}>()

const sizeOptions = [
  { label: '10', value: 10 },
  { label: '25', value: 25 },
  { label: '50', value: 50 },
  { label: '100', value: 100 },
]

const sizeModel = computed({
  get: () => props.pageSize,
  set: (v) => emit('update:pageSize', Number(v)),
})
</script>

<template>
  <div class="wsp-pager" v-if="total > 0 || totalPages > 0">
    <label class="size">
      <span>{{ total }}</span>
      <SearchableSelect
        v-model="sizeModel"
        :options="sizeOptions"
        input-class="pager-select"
      />
    </label>
    <button type="button" class="wsp-btn ghost" :disabled="page <= 1" @click="emit('update:page', page - 1)">‹</button>
    <span>{{ page }} / {{ totalPages || 1 }}</span>
    <button type="button" class="wsp-btn ghost" :disabled="page >= totalPages" @click="emit('update:page', page + 1)">›</button>
  </div>
</template>

<style scoped>
.wsp-pager {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  gap: .55rem;
  flex-wrap: wrap;
  color: var(--wsp-muted);
  font-size: .9rem;
  font-weight: 500;
}
.size {
  display: inline-flex;
  align-items: center;
  gap: .4rem;
}
.size :deep(.pager-select.p-select) {
  width: auto;
  min-width: 4.8rem;
}
.size :deep(.pager-select .p-select-label) {
  padding: .35rem .55rem;
}
.wsp-pager .wsp-btn {
  min-width: 2.4rem;
  padding: .4rem .65rem;
}
.wsp-pager .wsp-btn:disabled {
  opacity: .4;
  cursor: not-allowed;
  transform: none;
}
</style>
