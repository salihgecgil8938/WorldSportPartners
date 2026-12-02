<script setup lang="ts">
defineProps<{
  page: number
  pageSize: number
  totalPages: number
  total: number
}>()
const emit = defineEmits<{
  (e: 'update:page', value: number): void
  (e: 'update:pageSize', value: number): void
}>()

const sizes = [10, 25, 50, 100]
</script>

<template>
  <div class="wsp-pager" v-if="total > 0 || totalPages > 0">
    <label class="size">
      <span>{{ total }}</span>
      <select
        class="wsp-select"
        :value="pageSize"
        @change="emit('update:pageSize', Number(($event.target as HTMLSelectElement).value))"
      >
        <option v-for="s in sizes" :key="s" :value="s">{{ s }}</option>
      </select>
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
.size .wsp-select {
  width: auto;
  min-width: 4.5rem;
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
