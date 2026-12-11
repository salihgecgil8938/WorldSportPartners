<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import MultiSelect from 'primevue/multiselect'

export type SelectOption = {
  label: string
  value: string
}

const props = withDefaults(defineProps<{
  modelValue: string[]
  options: SelectOption[]
  placeholder?: string
  disabled?: boolean
  filter?: boolean
  maxSelectedLabels?: number
}>(), {
  filter: true,
  disabled: false,
  maxSelectedLabels: 3,
})

const emit = defineEmits<{
  'update:modelValue': [value: string[]]
}>()

const { t } = useI18n()

const value = computed({
  get: () => props.modelValue,
  set: (v) => emit('update:modelValue', Array.isArray(v) ? v.map(String) : []),
})
</script>

<template>
  <MultiSelect
    v-model="value"
    :options="options"
    option-label="label"
    option-value="value"
    :placeholder="placeholder || t('common.filterSelect')"
    :disabled="disabled"
    :filter="filter"
    display="chip"
    :max-selected-labels="maxSelectedLabels"
    :selected-items-label="t('notifications.usersSelected', { n: modelValue.length })"
    :filter-placeholder="t('common.filterSelect')"
    :empty-filter-message="t('common.noFilterResults')"
    :class="['adm-search-select', 'adm-multi-select']"
    fluid
  />
</template>

<style scoped>
:deep(.adm-multi-select) {
  width: 100%;
}
</style>
